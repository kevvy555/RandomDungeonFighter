namespace RandomDungeonFighter.CoreGameEngine.BodyGeneration;

/// <summary>Common region vocabulary for UI and generation. A final '*'
/// denotes a section-name prefix; exact names take precedence for materials.
/// Noise layers remain additive in their declared order.</summary>
public static class CreatureSurfaceRegions
{
    public static bool Matches(string region,string section)=>region=="*"||
        (region.EndsWith('*')?section.StartsWith(region[..^1],StringComparison.Ordinal):
            string.Equals(region,section,StringComparison.Ordinal));

    public static IReadOnlyList<string> For(CreatureTopology topology)
    {
        topology.Validate();var regions=new List<string>{"*"};
        if(topology.Plan==CreatureTopology.Humanoid.Plan)
        {
            regions.AddRange(Enum.GetNames<BodySectionId>());
            regions.AddRange(["Head","Horns","Claws","Fangs","Tusks","Tail_*","Spikes","Plates"]);
        }
        else if(topology.Plan==CreatureTopology.Serpentine.Plan)
        {
            regions.AddRange(["SerpentineBody","Head","Jaw","Eye_*","Pupil_*","Nostril_*","Fangs","Teeth","Tongue*","Horns","Spikes","Crest","Fins","Rattle","Hood_*"]);
        }
        else
        {
            regions.AddRange(["Carapace","Pedicel","Abdomen","LeftFang*","RightFang*"]);
            if(topology.Pedipalps)regions.AddRange(["LeftPedipalp*","RightPedipalp*"]);
            for(var i=1;i<=topology.LegPairs;i++)regions.AddRange([$"LeftLeg{i}_*",$"RightLeg{i}_*"]);
        }
        return regions.AsReadOnly();
    }
}
