using Api.Data;
using Microsoft.EntityFrameworkCore;
using System.Globalization;

namespace Api.Features;

public static class Dashboard
{
    public static DateOnly Today(TimeProvider clock) =>
        DateOnly.FromDateTime(clock.GetUtcNow().ToOffset(TimeSpan.FromHours(7)).DateTime);

    public record MonthlyTotal(string Month, long Revenue, long Tool, long Profit, long Paid, long Due, int Done);

    public static void MapDashboard(this RouteGroupBuilder api)
    {
        api.MapGet("/dashboard/summary", async (LedgerDb db, TimeProvider clock) =>
        {
            var today = Today(clock);
            var start = new DateOnly(today.Year, today.Month, 1);
            var first = start.AddMonths(-5);
            var next = start.AddMonths(1);
            var active = db.Orders.AsNoTracking().Where(o => o.Status != "huy");
            var totals = await active.GroupBy(o => 1).Select(g => new
            {
                AllProfit = g.Sum(o => o.Price - o.ToolCost - o.OtherCost),
                Due = g.Sum(o => o.Price - o.PaidAmount),
                Working = g.Count(o => o.Status == "dang-lam")
            }).FirstOrDefaultAsync();
            var groups = await active.Where(o => o.ReceivedDate >= first && o.ReceivedDate < next)
                .GroupBy(o => new { o.ReceivedDate.Year, o.ReceivedDate.Month })
                .Select(g => new
                {
                    g.Key.Year,
                    g.Key.Month,
                    Revenue = g.Sum(o => o.Price),
                    Tool = g.Sum(o => o.ToolCost),
                    Profit = g.Sum(o => o.Price - o.ToolCost - o.OtherCost),
                    Paid = g.Sum(o => o.PaidAmount),
                    Due = g.Sum(o => o.Price - o.PaidAmount),
                    Done = g.Count(o => o.Status == "xong")
                }).ToListAsync();
            var months = Enumerable.Range(0, 6).Select(i =>
            {
                var date = first.AddMonths(i);
                var row = groups.SingleOrDefault(r => r.Year == date.Year && r.Month == date.Month);
                return new MonthlyTotal(date.ToString("yyyy-MM", CultureInfo.InvariantCulture), row?.Revenue ?? 0,
                    row?.Tool ?? 0, row?.Profit ?? 0, row?.Paid ?? 0, row?.Due ?? 0, row?.Done ?? 0);
            }).ToArray();
            var until = today.AddDays(7);
            var urgent = await active.Where(o => o.Status != "xong" && o.Deadline <= until)
                .OrderBy(o => o.Deadline).ToListAsync();
            return new
            {
                months,
                current = months[^1],
                previous = months[^2],
                allProfit = totals?.AllProfit ?? 0,
                due = totals?.Due ?? 0,
                working = totals?.Working ?? 0,
                urgent
            };
        });
    }
}
