using System;

namespace PickaxeFall
{
    public enum DailyGoal { MineBlocks, MineOre, MineResource, FinishRuns, ReachDepth, SellCoins, Repair, Detonate, Chest, Structure, Obsidian, Seal, Travel, Dash, Plunge, Strong, Variety, Value, Equipped, Deep }

    [Serializable]
    public sealed class DailyTask
    {
        public DailyGoal goal;
        public BlockKind resource;
        public long target, progress, reward;
        public bool claimed;
        public DailyTask Copy() => (DailyTask)MemberwiseClone();
        public void Validate()
        {
            if (!Enum.IsDefined(typeof(DailyGoal), goal) || target < 1 || target > 100000 ||
                progress < 0 || progress > target || reward < 1 || reward > 10000 ||
                claimed && progress < target || goal == DailyGoal.MineResource && !ResourceInventory.IsResource(resource))
                throw new InvalidOperationException("Invalid daily task.");
        }
    }

    [Serializable]
    public sealed class ProfileJournal
    {
        public long miningTicks, completedRuns, soldCoins, chests, workbenches, trialsWon, abilities;
        public long bestRunValue, bestRunBlocks, longestRunTicks, dailyRewardsClaimed;
        // A high-water day prevents clock rollback from regenerating already claimed tasks.
        public DeepJournal deep=new();
        public long day = -1;
        public DailyTask[] tasks = Array.Empty<DailyTask>();
        public ProfileJournal Copy()
        {
            var copy = (ProfileJournal)MemberwiseClone();
            copy.deep=deep.Copy();
            copy.tasks = Array.ConvertAll(tasks, task => task.Copy());
            return copy;
        }
        public void Validate()
        {
            foreach (long n in new[] { miningTicks, completedRuns, soldCoins, chests, workbenches, trialsWon,
                abilities, bestRunValue, bestRunBlocks, longestRunTicks, dailyRewardsClaimed })
                if (n < 0) throw new InvalidOperationException("Invalid journal statistics.");
            if(deep==null || deep.history?.Length!=20 || deep.seconds?.Length!=20 || deep.milestones?.Length!=3 || deep.cursor<0 || deep.cursor>=20)
                throw new InvalidOperationException("Invalid journal history.");
            if (day < -1 || day > 3652058 || tasks == null || (day<0?tasks.Length!=0:tasks.Length!=3&&tasks.Length!=5))
                throw new InvalidOperationException("Invalid daily journal.");
            foreach (var task in tasks) { if (task == null) throw new InvalidOperationException("Missing daily task."); task.Validate(); }
        }
        public void Record(DailyGoal goal, long amount = 1, BlockKind resource = BlockKind.Dirt)
        {
            if (amount <= 0) return;
            foreach (var task in tasks)
            {
                if (task.goal != goal || task.goal == DailyGoal.MineResource && task.resource != resource) continue;
                task.progress = goal is DailyGoal.ReachDepth or DailyGoal.Variety or DailyGoal.Value or DailyGoal.Travel
                    ? Math.Min(task.target, Math.Max(task.progress, amount))
                    : task.progress + Math.Min(amount, task.target - task.progress);
            }
        }
        public static long Add(long value, long amount) => value + Math.Min(Math.Max(0, amount), long.MaxValue - value);
    }

    public static class DailyTasks
    {
        public const long DayMilliseconds = 86400000;
        public static bool Ensure(PlayerProfile profile, long utcMilliseconds)
        {
            long day = Math.Max(0, utcMilliseconds) / DayMilliseconds;
            if (day < profile.journal.day) return false;
            if (day == profile.journal.day)
            {
                // Keep all three existing challenges and their rewards on upgrade day.
                if (profile.journal.tasks.Length != 3) return false;
                var expanded = new System.Collections.Generic.List<DailyTask>(profile.journal.tasks);
                var rng = new Random(unchecked((int)day * 7919 + 63847));
                while (expanded.Count < 5) expanded.Add(DeepJournal.Choose(profile,rng,expanded));
                profile.journal.tasks = expanded.ToArray();
                return true;
            }
            var random = new Random(unchecked((int)day * 7919 + 63847));
            var list=new System.Collections.Generic.List<DailyTask>{DeepJournal.Create(profile,DailyGoal.MineBlocks)};
            while(list.Count<5)list.Add(DeepJournal.Choose(profile,random,list));
            var tasks=list.ToArray();
            profile.journal.deep.changed=profile.journal.deep.bonus=false;
            profile.journal.deep.visited=0;
            profile.journal.day = day;
            profile.journal.tasks = tasks;
            return true;
        }
    }

    public sealed partial class EconomyService
    {
        // Injected by the player; lab workers keep time-dependent tasks disabled.
        public Func<long> JournalTime { get; set; }
        public void RefreshDailyTasks() { if (JournalTime != null) DailyTasks.Ensure(Profile, JournalTime()); }
        public bool TryClaimDaily(int index, long expectedDay)
        {
            RefreshDailyTasks();
            if (index < 0 || index >= Profile.journal.tasks.Length || Profile.journal.day != expectedDay)
            { LastError = L.T("Задания обновились. Проверь новый список."); return false; }
            var task = Profile.journal.tasks[index];
            if (task.claimed || task.progress < task.target) { LastError = L.T("Задание ещё не выполнено или награда уже получена."); return false; }
            var next = Profile.Copy();
            try { next.coins = checked(next.coins + task.reward); }
            catch (OverflowException) { LastError = L.T("Слишком большая сумма."); return false; }
            next.journal.tasks[index].claimed = true;
            next.journal.dailyRewardsClaimed = ProfileJournal.Add(next.journal.dailyRewardsClaimed, 1);
            return Commit(next);
        }
        void RecordSale(PlayerProfile next, long value)
        {
            next.journal.soldCoins = ProfileJournal.Add(next.journal.soldCoins, value);
            next.journal.Record(DailyGoal.SellCoins, value);
        }
    }
}
