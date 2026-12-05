namespace MineIT.WorldGeneration.Terrain.Hydrology.Inland;

/// <summary>
/// Deterministically solves flow, runoff accumulation, and standing lakes for one hydrology grid.
/// The input cells are treated as immutable so callers can retain or reuse their sampled source grid.
/// </summary>
internal static class InlandHydrologySolver
{
    private static readonly (int Dx, int Dz)[] NeighborOffsets =
    [
        (-1, -1), (0, -1), (1, -1),
        (-1, 0), (1, 0),
        (-1, 1), (0, 1), (1, 1),
    ];

    public static HydroCell[] Solve(
        IReadOnlyList<HydroCell> sourceCells,
        int stride,
        double cellSizeMeters)
    {
        ArgumentNullException.ThrowIfNull(sourceCells);
        if (stride <= 0)
            throw new ArgumentOutOfRangeException(nameof(stride), stride, "Stride must be positive.");
        if (!double.IsFinite(cellSizeMeters) || cellSizeMeters <= 0d)
        {
            throw new ArgumentOutOfRangeException(
                nameof(cellSizeMeters),
                cellSizeMeters,
                "Cell size must be finite and positive.");
        }
        if (sourceCells.Count != checked(stride * stride))
        {
            throw new ArgumentException(
                "The hydrology source grid must contain stride squared cells.",
                nameof(sourceCells));
        }

        var cells = new HydroCell[sourceCells.Count];
        for (var i = 0; i < sourceCells.Count; i++)
            cells[i] = CanonicalizeSourceCell(sourceCells[i]);

        AssignFlowTargets(cells, stride);
        AccumulateRunoff(cells);
        FillLakesFromSinks(cells, stride, cellSizeMeters);
        return cells;
    }

    private static HydroCell CanonicalizeSourceCell(HydroCell source) => new(
        ElevationMeters: source.ElevationMeters,
        Rainfall01: source.Rainfall01,
        Evaporation01: source.Evaporation01,
        FlowTargetIndex: -1,
        FlowAccumulation: 0d,
        IsOcean: source.IsOcean,
        IsSink: false,
        IsLake: false,
        WaterLevelMeters: source.IsOcean ? source.WaterLevelMeters : 0d,
        LakeId: 0,
        EquivalentMajorRadiusMeters: 0d,
        HasOutflow: false,
        SpillCellIndex: -1,
        IsRiver: false,
        RiverId: 0,
        RiverWidthMeters: 0d,
        RiverDepthMeters: 0d);

    private static void AssignFlowTargets(HydroCell[] cells, int stride)
    {
        for (var z = 0; z < stride; z++)
        {
            for (var x = 0; x < stride; x++)
            {
                var index = (z * stride) + x;
                var cell = cells[index];
                if (cell.IsOcean)
                {
                    cells[index] = cell with { FlowTargetIndex = -1, IsSink = false };
                    continue;
                }

                var bestIndex = -1;
                var bestElevation = cell.ElevationMeters;
                foreach (var (dx, dz) in NeighborOffsets)
                {
                    var nx = x + dx;
                    var nz = z + dz;
                    if (nx < 0 || nz < 0 || nx >= stride || nz >= stride)
                        continue;

                    var neighborIndex = (nz * stride) + nx;
                    var neighbor = cells[neighborIndex];
                    if (neighbor.ElevationMeters < bestElevation)
                    {
                        bestElevation = neighbor.ElevationMeters;
                        bestIndex = neighborIndex;
                    }
                }

                cells[index] = cell with
                {
                    FlowTargetIndex = bestIndex,
                    IsSink = bestIndex < 0,
                };
            }
        }
    }

    private static void AccumulateRunoff(HydroCell[] cells)
    {
        var order = new int[cells.Length];
        for (var i = 0; i < cells.Length; i++)
        {
            order[i] = i;
            var cell = cells[i];
            if (cell.IsOcean)
                continue;

            var runoff = Math.Max(
                0d,
                cell.Rainfall01 - (cell.Evaporation01 * InlandHydrologyTuning.RunoffEvaporationScale));
            cells[i] = cell with { FlowAccumulation = runoff };
        }

        Array.Sort(order, (a, b) => cells[b].ElevationMeters.CompareTo(cells[a].ElevationMeters));

        foreach (var index in order)
        {
            var cell = cells[index];
            if (cell.IsOcean || cell.FlowTargetIndex < 0)
                continue;

            var target = cells[cell.FlowTargetIndex];
            if (target.IsOcean)
                continue;

            cells[cell.FlowTargetIndex] = target with
            {
                FlowAccumulation = target.FlowAccumulation + cell.FlowAccumulation,
            };
        }
    }

    private static void FillLakesFromSinks(
        HydroCell[] cells,
        int stride,
        double cellSizeMeters)
    {
        var reverseFlow = BuildReverseFlow(cells);
        var lakeId = 0;
        for (var sinkIndex = 0; sinkIndex < cells.Length; sinkIndex++)
        {
            var sink = cells[sinkIndex];
            if (!sink.IsSink || sink.IsOcean || sink.IsLake)
                continue;

            if (sink.FlowAccumulation < InlandHydrologyTuning.MinLakeCatchmentAccumulation)
                continue;

            var catchment = TraceCatchment(reverseFlow, cells, sinkIndex);
            if (catchment.Count < InlandHydrologyTuning.MinLakeAreaCells)
                continue;

            var floorElevation = double.PositiveInfinity;
            var evaporationSum = 0d;
            foreach (var cellIndex in catchment)
            {
                var cell = cells[cellIndex];
                if (cell.ElevationMeters < floorElevation)
                    floorElevation = cell.ElevationMeters;
                evaporationSum += cell.Evaporation01;
            }

            if (!TryFindSpill(cells, stride, catchment, out var spillIndex, out var spillElevation))
                continue;

            if (spillElevation - floorElevation < InlandHydrologyTuning.MinLakeDepressionMeters)
                continue;

            // FlowAccumulation at the sink already contains the local runoff from every cell in
            // this catchment. Summing local runoff again would count the same water twice.
            var waterInput = sink.FlowAccumulation;
            var waterLoss = catchment.Count * InlandHydrologyTuning.EvaporationLossPerCell
                * (0.25d + (evaporationSum / catchment.Count));

            if (waterInput <= waterLoss)
                continue;

            var fillRatio = Math.Clamp((waterInput - waterLoss) / Math.Max(waterInput, 1d), 0.15d, 1d);
            var waterLevel = floorElevation
                + ((spillElevation - floorElevation - InlandHydrologyTuning.SpillFillEpsilonMeters) * fillRatio);
            waterLevel = Math.Min(waterLevel, spillElevation - InlandHydrologyTuning.SpillFillEpsilonMeters);
            if (waterLevel <= floorElevation)
                continue;

            var inundatedCellCount = 0;
            foreach (var cellIndex in catchment)
            {
                if (cells[cellIndex].ElevationMeters < waterLevel)
                    inundatedCellCount++;
            }

            if (inundatedCellCount == 0)
                continue;

            var hasOutflow = fillRatio >= 0.92d;
            lakeId++;
            var areaSquareMeters = inundatedCellCount
                * cellSizeMeters
                * cellSizeMeters;
            var equivalentRadius = Math.Sqrt(areaSquareMeters / Math.PI);

            foreach (var cellIndex in catchment)
            {
                var cell = cells[cellIndex];
                if (cell.ElevationMeters >= waterLevel)
                    continue;

                cells[cellIndex] = cell with
                {
                    IsLake = true,
                    WaterLevelMeters = waterLevel,
                    LakeId = lakeId,
                    EquivalentMajorRadiusMeters = equivalentRadius,
                    HasOutflow = hasOutflow,
                    SpillCellIndex = spillIndex,
                };
            }
        }
    }

    private static List<int>[] BuildReverseFlow(HydroCell[] cells)
    {
        var reverse = new List<int>[cells.Length];
        for (var i = 0; i < cells.Length; i++)
            reverse[i] = [];

        for (var i = 0; i < cells.Length; i++)
        {
            var target = cells[i].FlowTargetIndex;
            if (target >= 0)
                reverse[target].Add(i);
        }

        return reverse;
    }

    private static HashSet<int> TraceCatchment(List<int>[] reverseFlow, HydroCell[] cells, int sinkIndex)
    {
        var catchment = new HashSet<int>();
        var stack = new Stack<int>();
        stack.Push(sinkIndex);
        while (stack.Count > 0)
        {
            var index = stack.Pop();
            if (!catchment.Add(index))
                continue;

            foreach (var upstream in reverseFlow[index])
            {
                if (!cells[upstream].IsOcean)
                    stack.Push(upstream);
            }
        }

        return catchment;
    }

    private static bool TryFindSpill(
        HydroCell[] cells,
        int stride,
        HashSet<int> catchment,
        out int spillIndex,
        out double spillElevation)
    {
        spillIndex = -1;
        spillElevation = double.PositiveInfinity;

        foreach (var cellIndex in catchment)
        {
            var x = cellIndex % stride;
            var z = cellIndex / stride;
            foreach (var (dx, dz) in NeighborOffsets)
            {
                var nx = x + dx;
                var nz = z + dz;
                if (nx < 0 || nz < 0 || nx >= stride || nz >= stride)
                    continue;

                var neighborIndex = (nz * stride) + nx;
                if (catchment.Contains(neighborIndex))
                    continue;

                // The crossing cannot pass below either cell on the boundary edge. Using only
                // the outside cell can place the spill surface below the catchment-side rim.
                var crossingElevation = Math.Max(
                    cells[cellIndex].ElevationMeters,
                    cells[neighborIndex].ElevationMeters);
                if (crossingElevation < spillElevation
                    || (crossingElevation == spillElevation && neighborIndex < spillIndex))
                {
                    spillElevation = crossingElevation;
                    spillIndex = neighborIndex;
                }
            }
        }

        return spillIndex >= 0 && !double.IsInfinity(spillElevation);
    }
}
