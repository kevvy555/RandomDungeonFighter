using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using System.Linq;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;
using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Collision;
using RandomDungeonFighter.CoreGameEngine.World.Generation;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;
using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Collision;
using RandomDungeonFighter.CoreGameEngine.World.Generation;

namespace RandomDungeonFighter.GraphicsEngine.Services.Rendering;

/// <summary>
/// Renders smooth dungeon walls using proper marching squares contour tracing with curve smoothing.
/// </summary>
public sealed class ContourRenderer
{
    private readonly GraphicsDevice _device;
    private Texture2D? _px;
    private BasicEffect? _basicEffect;

    // Edge directions for marching squares
    private enum EdgeDir { None = 0, North = 1, East = 2, South = 4, West = 8 }

    public ContourRenderer(GraphicsDevice device)
    {
        _device = device;
    }

    private void EnsurePixel()
    {
        if (_px is not null) return;
        _px = new Texture2D(_device, 1, 1);
        _px.SetData(new[] { Color.White });
    }

    private void EnsureBasicEffect()
    {
        if (_basicEffect is not null) return;
        _basicEffect = new BasicEffect(_device)
        {
            VertexColorEnabled = true,
            TextureEnabled = false
        };
    }

    /// <summary>
    /// Extract and render smooth wall contours from the dungeon map.
    /// </summary>
    public void Draw(SpriteBatch spriteBatch, SegmentWorld world, Vector2 origin, float tileSize)
    {
        EnsurePixel();
        
        var map = world.Map;
        var contours = ExtractContours(map, tileSize);

        // Draw smoothed contours
        foreach (var contour in contours)
        {
            if (contour.Count < 3) continue;

            var smoothed = contour.Count switch
            {
                <= 6 => SmoothContour(contour, iterations: 1),
                > 8 => SmoothContour(contour, iterations: 2),
                _ => contour
            };
            DrawContour(spriteBatch, smoothed, origin, Color.Cyan, thickness: 2f);
        }
    }

    public void DrawStencilMask(SegmentWorld world, Vector2 origin, float tileSize, bool isExterior)
    {
        EnsureBasicEffect();

        var map = world.Map;
        var contours = ExtractContours(map, tileSize);
        var viewport = _device.Viewport;

        _basicEffect.World = Matrix.Identity;
        _basicEffect.View = Matrix.Identity;
        _basicEffect.Projection = Matrix.CreateOrthographicOffCenter(
            0, viewport.Width, viewport.Height, 0, 0, 1);

        // Sort contours by area to identify exterior vs interior
        // Larger contours are likely exterior boundaries, smaller ones are interior islands
        var contoursWithArea = contours
            .Select(c => new { Contour = c, Area = MathF.Abs(SignedArea(c)) })
            .OrderByDescending(x => x.Area)
            .ToList();

        if (contoursWithArea.Count == 0) return;

        // The largest contour is the main exterior boundary
        var largestArea = contoursWithArea[0].Area;
        var areaThreshold = largestArea * 0.5f; // Contours > 50% of largest are considered exterior

        foreach (var item in contoursWithArea)
        {
            var contour = item.Contour;
            if (contour.Count < 3) continue;

            // Determine if this is exterior or interior based on relative size
            bool isThisExterior = item.Area > areaThreshold;

            // Only render contours matching the requested type
            if (isThisExterior != isExterior) continue;

            var smoothed = SmoothContour(contour, iterations: 2);
            
            // All contours should be counter-clockwise for consistent stencil rendering
            EnsureCounterClockwise(smoothed);
            
            // Offset the contour to ensure it properly covers edge tiles
            // Exterior contours: slight outward expansion
            // Interior contours: slight inward contraction
            float offset = isExterior ? tileSize * 0.25f : -tileSize * 0.25f;
            var offsetContour = OffsetContour(smoothed, offset);
            
            var triangles = TriangulatePolygon(offsetContour);
            if (triangles.Count == 0) continue;

            var vertices = new VertexPositionColor[triangles.Count];
            for (int i = 0; i < triangles.Count; i++)
            {
                var pos = triangles[i] + origin;
                vertices[i] = new VertexPositionColor(new Vector3(pos, 0), Color.White);
            }

            foreach (var pass in _basicEffect.CurrentTechnique.Passes)
            {
                pass.Apply();
                _device.DrawUserPrimitives(PrimitiveType.TriangleList, vertices, 0, vertices.Length / 3);
            }
        }
    }

    /// <summary>
    /// Extract all contours using proper marching squares algorithm.
    /// </summary>
    private List<List<Vector2>> ExtractContours(DensityMap map, float tileSize)
    {
        var contours = new List<List<Vector2>>();
        var visitedEdges = new HashSet<(int x, int y, EdgeDir dir)>();

        // Scan all cells for starting edges
        // Include cells at Width-1 and Height-1 since GetCellCase safely handles out-of-bounds samples
        for (int y = 0; y < map.Height; y++)
        {
            for (int x = 0; x < map.Width; x++)
            {
                int cellCase = GetCellCase(map, x, y);
                if (cellCase == 0 || cellCase == 15) continue; // No edges

                var edges = GetCellEdges(cellCase);

                foreach (var edge in edges)
                {
                    // Check if this edge has already been visited
                    if (visitedEdges.Contains((x, y, edge))) 
                        continue;

                    // Start tracing a new contour from this edge
                    // The tracing will mark both sides of edges as visited
                    var contour = TraceContour(map, x, y, edge, visitedEdges, tileSize);
                    if (contour.Count > 2)
                        contours.Add(contour);
                }
            }
        }

        return contours;
    }

    /// <summary>
    /// Mark the opposite side of an edge as visited to prevent tracing the same contour twice.
    /// </summary>
    private void MarkOppositeEdge(HashSet<(int, int, EdgeDir)> visitedEdges, int x, int y, EdgeDir edge)
    {
        switch (edge)
        {
            case EdgeDir.North:
                visitedEdges.Add((x, y - 1, EdgeDir.South));
                break;
            case EdgeDir.South:
                visitedEdges.Add((x, y + 1, EdgeDir.North));
                break;
            case EdgeDir.East:
                visitedEdges.Add((x + 1, y, EdgeDir.West));
                break;
            case EdgeDir.West:
                visitedEdges.Add((x - 1, y, EdgeDir.East));
                break;
        }
    }

    /// <summary>
    /// Get the marching squares case (0-15) for a 2x2 cell.
    /// </summary>
    private int GetCellCase(DensityMap map, int x, int y)
    {
        int caseIndex = 0;
        if (map.Sample(x, y) > 0) caseIndex |= 1;           // top-left
        if (map.Sample(x + 1, y) > 0) caseIndex |= 2;       // top-right
        if (map.Sample(x + 1, y + 1) > 0) caseIndex |= 4;   // bottom-right
        if (map.Sample(x, y + 1) > 0) caseIndex |= 8;       // bottom-left
        return caseIndex;
    }

    /// <summary>
    /// Get edge directions for a given marching squares case.
    /// Returns edges in consistent winding order.
    /// Note: This gives edges that trace CLOCKWISE around solid regions.
    /// For interior holes, we need to ensure the contour wraps the solid island.
    /// </summary>
    private List<EdgeDir> GetCellEdges(int caseIndex)
    {
        // Marching squares lookup table for all 16 cases
        // Each case returns edges that trace the boundary between solid and empty
        return caseIndex switch
        {
            0 => new List<EdgeDir>(), // No edges
            1 => new List<EdgeDir> { EdgeDir.West, EdgeDir.North }, // TL corner
            2 => new List<EdgeDir> { EdgeDir.North, EdgeDir.East }, // TR corner
            3 => new List<EdgeDir> { EdgeDir.West, EdgeDir.East }, // Top edge
            4 => new List<EdgeDir> { EdgeDir.East, EdgeDir.South }, // BR corner
            5 => new List<EdgeDir> { EdgeDir.West, EdgeDir.North, EdgeDir.East, EdgeDir.South }, // Saddle (ambiguous)
            6 => new List<EdgeDir> { EdgeDir.North, EdgeDir.South }, // Right edge
            7 => new List<EdgeDir> { EdgeDir.West, EdgeDir.South }, // TR + BR
            8 => new List<EdgeDir> { EdgeDir.South, EdgeDir.West }, // BL corner
            9 => new List<EdgeDir> { EdgeDir.South, EdgeDir.North }, // Left edge
            10 => new List<EdgeDir> { EdgeDir.North, EdgeDir.East, EdgeDir.South, EdgeDir.West }, // Saddle (ambiguous)
            11 => new List<EdgeDir> { EdgeDir.South, EdgeDir.East }, // TL + BL
            12 => new List<EdgeDir> { EdgeDir.East, EdgeDir.West }, // Bottom edge
            13 => new List<EdgeDir> { EdgeDir.East, EdgeDir.North }, // TL + BR
            14 => new List<EdgeDir> { EdgeDir.North, EdgeDir.West }, // TR + BL
            15 => new List<EdgeDir>(), // All solid, no edges
            _ => new List<EdgeDir>()
        };
    }

    /// <summary>
    /// Trace a complete contour starting from a given edge.
    /// </summary>
    private List<Vector2> TraceContour(DensityMap map, int startX, int startY, EdgeDir startEdge, 
        HashSet<(int, int, EdgeDir)> visitedEdges, float tileSize)
    {
        var contour = new List<Vector2>();
        int x = startX, y = startY;
        var currentEdge = startEdge;
        int maxSteps = 10000;
        int steps = 0;

        // Mark the starting edge and its opposite to prevent duplicate contours
        visitedEdges.Add((startX, startY, startEdge));
        MarkOppositeEdge(visitedEdges, startX, startY, startEdge);

        do
        {
            // Add the point where this edge exits the current cell
            var exitPoint = GetEdgeExitPoint(x, y, currentEdge, tileSize);
            contour.Add(exitPoint);

            // Move to the next cell through this edge
            (int nx, int ny) = MoveToNextCell(x, y, currentEdge);
            
            // Find the edge we entered the new cell through
            var entryEdge = GetOppositeEdge(currentEdge);
            
            // Check if we've moved outside the valid cell grid
            // Note: We allow cells at Width-1 and Height-1 because GetCellCase
            // safely handles out-of-bounds samples (returns solid/1.0)
            if (nx < 0 || ny < 0 || nx >= map.Width || ny >= map.Height)
                break; // Hit actual boundary
            
            int newCase = GetCellCase(map, nx, ny);
            if (newCase == 0 || newCase == 15)
                break; // No edges in next cell

            // Find the exit edge from the new cell (can't be the entry edge)
            var exitEdge = FindExitEdge(newCase, entryEdge);
            if (exitEdge == EdgeDir.None)
                break; // Dead end

            // Mark this edge as visited (and the opposite side too)
            visitedEdges.Add((nx, ny, exitEdge));
            MarkOppositeEdge(visitedEdges, nx, ny, exitEdge);

            // Move to next cell
            x = nx;
            y = ny;
            currentEdge = exitEdge;
            steps++;

            // Check if we've completed the loop
            if (x == startX && y == startY && currentEdge == startEdge)
                break;

        } while (steps < maxSteps);

        return contour;
    }

    /// <summary>
    /// Get the point where an edge exits a cell (midpoint of that edge).
    /// </summary>
    private Vector2 GetEdgeExitPoint(int x, int y, EdgeDir edge, float tileSize)
    {
        var half = tileSize * 0.5f;
        float x0 = (x * tileSize) + half;
        float y0 = (y * tileSize) + half;
        float x1 = ((x + 1) * tileSize) + half;
        float y1 = ((y + 1) * tileSize) + half;

        return edge switch
        {
            EdgeDir.North => new Vector2((x0 + x1) * 0.5f, y0),
            EdgeDir.East => new Vector2(x1, (y0 + y1) * 0.5f),
            EdgeDir.South => new Vector2((x0 + x1) * 0.5f, y1),
            EdgeDir.West => new Vector2(x0, (y0 + y1) * 0.5f),
            _ => Vector2.Zero
        };
    }

    /// <summary>
    /// Move to the next cell through a given edge.
    /// </summary>
    private (int x, int y) MoveToNextCell(int x, int y, EdgeDir edge)
    {
        return edge switch
        {
            EdgeDir.North => (x, y - 1),
            EdgeDir.East => (x + 1, y),
            EdgeDir.South => (x, y + 1),
            EdgeDir.West => (x - 1, y),
            _ => (x, y)
        };
    }

    /// <summary>
    /// Get the opposite edge direction.
    /// </summary>
    private EdgeDir GetOppositeEdge(EdgeDir edge)
    {
        return edge switch
        {
            EdgeDir.North => EdgeDir.South,
            EdgeDir.South => EdgeDir.North,
            EdgeDir.East => EdgeDir.West,
            EdgeDir.West => EdgeDir.East,
            _ => EdgeDir.None
        };
    }

    /// <summary>
    /// Find the exit edge from a cell given the entry edge.
    /// For most cases there's only one other edge; for saddles we need to pick correctly.
    /// </summary>
    private EdgeDir FindExitEdge(int cellCase, EdgeDir entryEdge)
    {
        var edges = GetCellEdges(cellCase);
        
        // For saddle points (cases 5 and 10), we have 2 separate contours crossing
        // We need to pair edges correctly to avoid crossing
        if (cellCase == 5) // Diagonal TL-BR
        {
            if (entryEdge == EdgeDir.North) return EdgeDir.East;
            if (entryEdge == EdgeDir.East) return EdgeDir.North;
            if (entryEdge == EdgeDir.South) return EdgeDir.West;
            if (entryEdge == EdgeDir.West) return EdgeDir.South;
        }
        else if (cellCase == 10) // Diagonal TR-BL
        {
            if (entryEdge == EdgeDir.North) return EdgeDir.West;
            if (entryEdge == EdgeDir.West) return EdgeDir.North;
            if (entryEdge == EdgeDir.South) return EdgeDir.East;
            if (entryEdge == EdgeDir.East) return EdgeDir.South;
        }
        
        // For non-saddle cases, just return the edge that isn't the entry
        foreach (var edge in edges)
        {
            if (edge != entryEdge)
                return edge;
        }

        return EdgeDir.None;
    }

    /// <summary>
    /// Smooth a contour using simple averaging.
    /// </summary>
    private List<Vector2> SmoothContour(List<Vector2> contour, int iterations)
    {
        if (contour.Count < 3) return contour;

        var smoothed = new List<Vector2>(contour);

        for (int iter = 0; iter < iterations; iter++)
        {
            var temp = new List<Vector2>();
            for (int i = 0; i < smoothed.Count; i++)
            {
                var prev = smoothed[(i - 1 + smoothed.Count) % smoothed.Count];
                var curr = smoothed[i];
                var next = smoothed[(i + 1) % smoothed.Count];

                // Simple average smoothing
                var avg = (prev + curr + curr + next) * 0.25f;
                temp.Add(avg);
            }
            smoothed = temp;
        }

        return smoothed;
    }

    /// <summary>
    /// Draw a contour as a connected line.
    /// </summary>
    private void DrawContour(SpriteBatch spriteBatch, List<Vector2> points, Vector2 origin, Color color, float thickness)
    {
        if (_px is null || points.Count < 2) return;

        for (int i = 0; i < points.Count; i++)
        {
            var p1 = points[i] + origin;
            var p2 = points[(i + 1) % points.Count] + origin;

            DrawLine(spriteBatch, p1, p2, color, thickness);
        }
    }

    /// <summary>
    /// Draw a line using a stretched 1x1 texture.
    /// </summary>
    private void DrawLine(SpriteBatch spriteBatch, Vector2 start, Vector2 end, Color color, float thickness)
    {
        if (_px is null) return;

        var delta = end - start;
        float length = delta.Length();
        if (length < 0.01f) return;
        
        float angle = MathF.Atan2(delta.Y, delta.X);

        spriteBatch.Draw(
            _px,
            start,
            null,
            color,
            angle,
            new Vector2(0, 0.5f),
            new Vector2(length, thickness),
            SpriteEffects.None,
            0);
    }

    private void EnsureCounterClockwise(List<Vector2> polygon)
    {
        if (polygon.Count < 3) return;
        if (SignedArea(polygon) < 0)
            polygon.Reverse();
    }

    private float SignedArea(List<Vector2> polygon)
    {
        float area = 0f;
        for (int i = 0; i < polygon.Count; i++)
        {
            var a = polygon[i];
            var b = polygon[(i + 1) % polygon.Count];
            area += (a.X * b.Y) - (b.X * a.Y);
        }
        return area * 0.5f;
    }

    private List<Vector2> TriangulatePolygon(List<Vector2> polygon)
    {
        var triangles = new List<Vector2>();
        if (polygon.Count < 3)
            return triangles;

        var remaining = new List<int>(polygon.Count);
        for (int i = 0; i < polygon.Count; i++)
            remaining.Add(i);

        int guard = 0;
        while (remaining.Count > 3 && guard < 10000)
        {
            bool earFound = false;
            for (int i = 0; i < remaining.Count; i++)
            {
                int prev = remaining[(i - 1 + remaining.Count) % remaining.Count];
                int curr = remaining[i];
                int next = remaining[(i + 1) % remaining.Count];

                if (!IsEar(polygon, remaining, prev, curr, next))
                    continue;

                triangles.Add(polygon[prev]);
                triangles.Add(polygon[curr]);
                triangles.Add(polygon[next]);
                remaining.RemoveAt(i);
                earFound = true;
                break;
            }

            if (!earFound)
                break;

            guard++;
        }

        if (remaining.Count == 3)
        {
            triangles.Add(polygon[remaining[0]]);
            triangles.Add(polygon[remaining[1]]);
            triangles.Add(polygon[remaining[2]]);
        }

        return triangles;
    }

    private bool IsEar(List<Vector2> polygon, List<int> remaining, int prevIdx, int currIdx, int nextIdx)
    {
        var a = polygon[prevIdx];
        var b = polygon[currIdx];
        var c = polygon[nextIdx];

        if (Cross2D(b - a, c - b) <= 0)
            return false;

        for (int i = 0; i < remaining.Count; i++)
        {
            int idx = remaining[i];
            if (idx == prevIdx || idx == currIdx || idx == nextIdx)
                continue;

            if (IsPointInTriangle(polygon[idx], a, b, c))
                return false;
        }

        return true;
    }

    private float Cross2D(Vector2 a, Vector2 b) => (a.X * b.Y) - (a.Y * b.X);

    private bool IsPointInTriangle(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
    {
        float d1 = Cross2D(p - a, b - a);
        float d2 = Cross2D(p - b, c - b);
        float d3 = Cross2D(p - c, a - c);

        bool hasNeg = (d1 < 0) || (d2 < 0) || (d3 < 0);
        bool hasPos = (d1 > 0) || (d2 > 0) || (d3 > 0);

        return !(hasNeg && hasPos);
    }

    /// <summary>
    /// Offset a contour outward (positive) or inward (negative) along its normals.
    /// </summary>
    private List<Vector2> OffsetContour(List<Vector2> contour, float distance)
    {
        if (contour.Count < 3) return contour;

        var offsetPoints = new List<Vector2>();

        for (int i = 0; i < contour.Count; i++)
        {
            var prev = contour[(i - 1 + contour.Count) % contour.Count];
            var curr = contour[i];
            var next = contour[(i + 1) % contour.Count];

            // Calculate edge normals
            var edge1 = curr - prev;
            var edge2 = next - curr;

            // Perpendicular vectors (90° rotation, pointing outward for CCW contours)
            var normal1 = new Vector2(-edge1.Y, edge1.X);
            var normal2 = new Vector2(-edge2.Y, edge2.X);

            // Normalize
            if (normal1.Length() > 0.001f) normal1.Normalize();
            if (normal2.Length() > 0.001f) normal2.Normalize();

            // Average normal at this vertex
            var avgNormal = (normal1 + normal2);
            if (avgNormal.Length() > 0.001f) avgNormal.Normalize();
            else avgNormal = normal1; // Fallback to edge normal

            // Offset the point
            offsetPoints.Add(curr + avgNormal * distance);
        }

        return offsetPoints;
    }
}
