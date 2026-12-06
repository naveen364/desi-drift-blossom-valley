using UnityEngine;
using UnityEngine.Profiling;

namespace DesiDrift.Optimization
{
    /// <summary>
    /// Memory budgets for a 4 GB mid-range phone. The game reserves most of
    /// the device for the OS and other apps; these are the in-game ceilings.
    /// CheckBudgets logs a warning (and returns false) when a ceiling is
    /// breached so QA can catch a leak before release. All numbers are in MB.
    /// </summary>
    public static class MemoryBudget
    {
        public const long TotalAppBudgetMb = 700;
        public const long TexturesBudgetMb = 256;
        public const long AudioBudgetMb = 64;
        public const long MeshesBudgetMb = 96;
        public const long ManagedHeapBudgetMb = 128;
        public const long GfxDriverBudgetMb = 180;

        public struct MemoryReport
        {
            public long totalAllocatedMb;
            public long managedHeapMb;
            public long gfxDriverMb;
            public long totalReservedMb;
            public bool withinBudget;
            public string breachedBudget;
        }

        public static MemoryReport GetReport()
        {
            long totalAllocated = Profiler.GetTotalAllocatedMemoryLong() / (1024 * 1024);
            long managedHeap = Profiler.GetMonoHeapSizeLong() / (1024 * 1024);
            long gfxDriver = Profiler.GetAllocatedMemoryForGraphicsDriver() / (1024 * 1024);
            long totalReserved = Profiler.GetTotalReservedMemoryLong() / (1024 * 1024);

            string breached = null;
            if (totalAllocated > TotalAppBudgetMb) breached = $"Total allocated {totalAllocated} MB > {TotalAppBudgetMb} MB";
            else if (managedHeap > ManagedHeapBudgetMb) breached = $"Managed heap {managedHeap} MB > {ManagedHeapBudgetMb} MB";
            else if (gfxDriver > GfxDriverBudgetMb) breached = $"Graphics driver {gfxDriver} MB > {GfxDriverBudgetMb} MB";

            return new MemoryReport
            {
                totalAllocatedMb = totalAllocated,
                managedHeapMb = managedHeap,
                gfxDriverMb = gfxDriver,
                totalReservedMb = totalReserved,
                withinBudget = breached == null,
                breachedBudget = breached
            };
        }

        public static bool CheckBudgets()
        {
            var report = GetReport();
            if (!report.withinBudget)
            {
                Debug.LogWarning($"[MemoryBudget] BREACHED: {report.breachedBudget}. Allocated {report.totalAllocatedMb} MB, heap {report.managedHeapMb} MB, gfx {report.gfxDriverMb} MB");
                return false;
            }
            Debug.Log($"[MemoryBudget] OK: allocated {report.totalAllocatedMb} MB / {TotalAppBudgetMb} MB, heap {report.managedHeapMb} MB, gfx {report.gfxDriverMb} MB");
            return true;
        }

        public static string GetBudgetTable()
        {
            return "Budget (MB) | Total app 700 | Textures 256 | Audio 64 | Meshes 96 | Managed heap 128 | Gfx driver 180";
        }
    }
}
