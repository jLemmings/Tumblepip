using System.Collections.Generic;
using System.Linq;

namespace Tumblepip.Session
{
    public enum Plant
    {
        Flower,
        Bush,
        Tree,
        Mushroom,
        House,
        Pip,
        Windmill,
        Balloon,
    }

    public enum MilestoneKind
    {
        Seeds,
        Chain,
        Puzzles,
        Blueprints,
    }

    /// <summary>What it takes to unlock something.</summary>
    public readonly struct Milestone
    {
        public Milestone(MilestoneKind kind, int amount)
        {
            Kind = kind;
            Amount = amount;
        }

        public MilestoneKind Kind { get; }
        public int Amount { get; }
    }

    /// <summary>What a player has done so far.</summary>
    public readonly struct Progress
    {
        public Progress(int seeds, int chain, int puzzles, int blueprints)
        {
            Seeds = seeds;
            Chain = chain;
            Puzzles = puzzles;
            Blueprints = blueprints;
        }

        public int Seeds { get; }
        public int Chain { get; }
        public int Puzzles { get; }
        public int Blueprints { get; }

        public int Of(MilestoneKind kind) => kind switch
        {
            MilestoneKind.Seeds => Seeds,
            MilestoneKind.Chain => Chain,
            MilestoneKind.Puzzles => Puzzles,
            _ => Blueprints,
        };

        public bool Has(Milestone milestone) => Of(milestone.Kind) >= milestone.Amount;
    }

    /// <summary>
    /// Every die that a player sinks is a seed. Seeds are never spent: the
    /// garden on the start screen grows with them.
    /// </summary>
    public static class Garden
    {
        /// <summary>For solving a blueprint, where no dice sink.</summary>
        public const int BlueprintSeeds = 5;

        /// <summary>In the order in which they grow, with the seeds that it takes.</summary>
        public static readonly IReadOnlyList<(Plant Plant, int Seeds)> Plants = new[]
        {
            (Plant.Flower, 5), (Plant.Bush, 20), (Plant.Tree, 45), (Plant.Flower, 80), (Plant.Mushroom, 125),
            (Plant.House, 180), (Plant.Tree, 250), (Plant.Flower, 330), (Plant.Pip, 420), (Plant.Bush, 530),
            (Plant.Mushroom, 660), (Plant.Windmill, 800), (Plant.Tree, 970), (Plant.Flower, 1160), (Plant.Balloon, 1400),
        };

        /// <summary>From <see cref="Hat.None"/> on. Null is there from the start.</summary>
        private static readonly Milestone?[] Hats =
        {
            null, new Milestone(MilestoneKind.Seeds, 60), new Milestone(MilestoneKind.Chain, 5),
            new Milestone(MilestoneKind.Blueprints, 10), new Milestone(MilestoneKind.Seeds, 600),
            new Milestone(MilestoneKind.Puzzles, 15),
        };

        private static readonly Milestone?[] Colours =
        {
            null, new Milestone(MilestoneKind.Seeds, 150), new Milestone(MilestoneKind.Puzzles, 5),
            new Milestone(MilestoneKind.Blueprints, 20), new Milestone(MilestoneKind.Chain, 8),
        };

        public static Milestone? MilestoneOf(Hat hat) => Hats[(int)hat];
        public static Milestone? MilestoneOf(Leaves leaves) => Colours[(int)leaves];

        /// <summary>How many of <see cref="Plants"/> have grown.</summary>
        public static int GrownWith(int seeds) => Plants.Count(p => p.Seeds <= seeds);

        public static bool IsUnlocked(Milestone? milestone, Progress progress) =>
            milestone == null || progress.Has(milestone.Value);

        /// <summary>Everything there is to see, to notice when there is more.</summary>
        public static int CountUnlocked(Progress progress) => GrownWith(progress.Seeds)
            + Hats.Count(m => IsUnlocked(m, progress)) + Colours.Count(m => IsUnlocked(m, progress));
    }
}
