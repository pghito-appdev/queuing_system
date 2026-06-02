using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Queuing.Models;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace Queuing.Controllers
{
    [Authorize]
    public class ReportsController : Controller
    {
        private readonly QueuingDbContext _context;

        public ReportsController(QueuingDbContext context)
        {
            _context = context;
        }

        // GET: Reports (view)
        public IActionResult Index()
        {
            return View();
        }

        // GET: Reports/GetTerminalsApi
        [HttpGet]
        [Route("[controller]/GetTerminalsApi")]
        public async Task<IActionResult> GetTerminalsApi()
        {
            var terminals = await _context.Terminals
                .OrderBy(t => t.Name)
                .Select(t => new { id = t.Id, text = t.Name })
                .ToListAsync();

            return Ok(terminals);
        }

        // GET: Reports/GetUsersApi
        [HttpGet]
        [Route("[controller]/GetUsersApi")]
        public async Task<IActionResult> GetUsersApi()
        {
            var users = await _context.Users
                .OrderBy(u => u.Username)
                .Select(u => new 
                { 
                    id = u.Id, 
                    text = u.Username,
                    fullName = $"{u.Firstname} {u.Lastname}".Trim()
                })
                .ToListAsync();

            return Ok(users);
        }

        // GET: Reports/GetAggregatedApi
        // period = "daily" | "monthly" | "yearly"
        // This now returns additional `statusCounts` for each row: a dictionary of status -> count
        [HttpGet]
        [Route("[controller]/GetAggregatedApi")]
        public async Task<IActionResult> GetAggregatedApi(
            string period = "daily",
            int? terminalId = null,
            int? userId = null,
            string? start = null,
            string? end = null)
        {
            // parse dates from query (expected format: yyyy-MM-dd)
            DateOnly startDate;
            DateOnly endDate;

            if (!string.IsNullOrWhiteSpace(start) && DateOnly.TryParseExact(start, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var s))
            {
                startDate = s;
            }
            else
            {
                // default to 30 days ago
                startDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-30));
            }

            if (!string.IsNullOrWhiteSpace(end) && DateOnly.TryParseExact(end, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var e))
            {
                endDate = e;
            }
            else
            {
                endDate = DateOnly.FromDateTime(DateTime.UtcNow);
            }

            // Base query: filter by date and optional terminal/user
            var baseQ = _context.Queues.AsQueryable();

            // Use Date property (DateOnly) for grouping - ensure it is within range
            baseQ = baseQ.Where(q => q.Date.CompareTo(startDate) >= 0 && q.Date.CompareTo(endDate) <= 0);

            if (terminalId.HasValue)
                baseQ = baseQ.Where(q => q.TerminalId == terminalId.Value);

            if (userId.HasValue)
                baseQ = baseQ.Where(q => q.UserId == userId.Value);

            // Projection depends on period
            object[] result;

            if (period.Equals("monthly", StringComparison.OrdinalIgnoreCase))
            {
                var rows = await baseQ
                    .GroupBy(q => new { q.TerminalId, q.UserId, Year = q.Date.Year, Month = q.Date.Month })
                    .Select(g => new
                    {
                        terminalId = g.Key.TerminalId,
                        userId = g.Key.UserId,
                        year = g.Key.Year,
                        month = g.Key.Month,
                        label = g.Key.Year + "-" + g.Key.Month.ToString("00"),
                        count = g.Count()
                    })
                    .ToListAsync();


                var statusRows = await baseQ
                    .GroupBy(q => new { q.TerminalId, q.UserId, Year = q.Date.Year, Month = q.Date.Month, q.Status })
                    .Select(g => new
                    {
                        terminalId = g.Key.TerminalId,
                        userId = g.Key.UserId,
                        year = g.Key.Year,
                        month = g.Key.Month,
                        status = g.Key.Status,
                        count = g.Count()
                    })
                    .ToListAsync();

                // join terminal names, user names and attach statusCounts
                result = rows
                    .Select(r =>
                    {
                        var dict = statusRows
                            .Where(sr => sr.terminalId == r.terminalId && sr.userId == r.userId && sr.year == r.year && sr.month == r.month)
                            .GroupBy(sr => sr.status)
                            .ToDictionary(g => g.Key ?? "Unassigned", g => g.Sum(x => x.count));

                        var terminal = r.terminalId == null ? null : _context.Terminals.Where(t => t.Id == r.terminalId).FirstOrDefault();
                        var user = r.userId == null ? null : _context.Users.Where(u => u.Id == r.userId).FirstOrDefault();

                        return new
                        {
                            terminalId = r.terminalId,
                            terminalName = terminal?.Name ?? "Unassigned",
                            userId = r.userId,
                            userName = user?.Username ?? "Unassigned",
                            userFullName = user != null ? $"{user.Firstname} {user.Lastname}".Trim() : "Unassigned",
                            label = r.label,
                            count = r.count,
                            statusCounts = dict
                        };
                    })
                    .ToArray();
            }
            else if (period.Equals("yearly", StringComparison.OrdinalIgnoreCase))
            {
                var rows = await baseQ
                    .GroupBy(q => new { q.TerminalId, q.UserId, Year = q.Date.Year })
                    .Select(g => new
                    {
                        terminalId = g.Key.TerminalId,
                        userId = g.Key.UserId,
                        year = g.Key.Year,
                        label = g.Key.Year.ToString(),
                        count = g.Count()
                    })
                    .ToListAsync();

                var statusRows = await baseQ
                    .GroupBy(q => new { q.TerminalId, q.UserId, Year = q.Date.Year, q.Status })
                    .Select(g => new
                    {
                        terminalId = g.Key.TerminalId,
                        userId = g.Key.UserId,
                        year = g.Key.Year,
                        status = g.Key.Status,
                        count = g.Count()
                    })
                    .ToListAsync();

                result = rows
                    .Select(r =>
                    {
                        var dict = statusRows
                            .Where(sr => sr.terminalId == r.terminalId && sr.userId == r.userId && sr.year == r.year)
                            .GroupBy(sr => sr.status)
                            .ToDictionary(g => g.Key ?? "Unassigned", g => g.Sum(x => x.count));

                        var terminal = r.terminalId == null ? null : _context.Terminals.Where(t => t.Id == r.terminalId).FirstOrDefault();
                        var user = r.userId == null ? null : _context.Users.Where(u => u.Id == r.userId).FirstOrDefault();

                        return new
                        {
                            terminalId = r.terminalId,
                            terminalName = terminal?.Name ?? "Unassigned",
                            userId = r.userId,
                            userName = user?.Username ?? "Unassigned",
                            userFullName = user != null ? $"{user.Firstname} {user.Lastname}".Trim() : "Unassigned",
                            label = r.label,
                            count = r.count,
                            statusCounts = dict
                        };
                    })
                    .ToArray();
            }
            else // daily (default)
            {
                var rows = await baseQ
                    .GroupBy(q => new { q.TerminalId, q.UserId, q.Date })
                    .Select(g => new
                    {
                        terminalId = g.Key.TerminalId,
                        userId = g.Key.UserId,
                        date = g.Key.Date,
                        label = g.Key.Date.ToString("yyyy-MM-dd"),
                        count = g.Count()
                    })
                    .ToListAsync();

                var statusRows = await baseQ
                    .GroupBy(q => new { q.TerminalId, q.UserId, q.Date, q.Status })
                    .Select(g => new
                    {
                        terminalId = g.Key.TerminalId,
                        userId = g.Key.UserId,
                        date = g.Key.Date,
                        status = g.Key.Status,
                        count = g.Count()
                    })
                    .ToListAsync();

                result = rows
                    .Select(r =>
                    {
                        var dict = statusRows
                            .Where(sr => sr.terminalId == r.terminalId && sr.userId == r.userId && sr.date == r.date)
                            .GroupBy(sr => sr.status)
                            .ToDictionary(g => g.Key ?? "Unassigned", g => g.Sum(x => x.count));

                        var terminal = r.terminalId == null ? null : _context.Terminals.Where(t => t.Id == r.terminalId).FirstOrDefault();
                        var user = r.userId == null ? null : _context.Users.Where(u => u.Id == r.userId).FirstOrDefault();

                        return new
                        {
                            terminalId = r.terminalId,
                            terminalName = terminal?.Name ?? "Unassigned",
                            userId = r.userId,
                            userName = user?.Username ?? "Unassigned",
                            userFullName = user != null ? $"{user.Firstname} {user.Lastname}".Trim() : "Unassigned",
                            label = r.label,
                            count = r.count,
                            statusCounts = dict
                        };
                    })
                    .ToArray();
            }

            return Ok(result);
        }

        // GET: Reports/GetQueueDetailsApi
        // Returns all queue entries for a given terminal + user + period + label (label format depends on period)
        [HttpGet]
        [Route("[controller]/GetQueueDetailsApi")]
        public async Task<IActionResult> GetQueueDetailsApi(
            string period = "daily",
            int? terminalId = null,
            int? userId = null,
            string? label = null)
        {
            if (string.IsNullOrWhiteSpace(label))
                return BadRequest("label is required");

            var q = _context.Queues.AsQueryable();

            if (terminalId.HasValue)
                q = q.Where(x => x.TerminalId == terminalId.Value);

            if (userId.HasValue)
                q = q.Where(x => x.UserId == userId.Value);

            // filter by label depending on period
            if (period.Equals("daily", StringComparison.OrdinalIgnoreCase))
            {
                if (!DateOnly.TryParseExact(label, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d))
                    return BadRequest("Invalid label for daily period. Expected yyyy-MM-dd");

                q = q.Where(x => x.Date == d);
            }
            else if (period.Equals("monthly", StringComparison.OrdinalIgnoreCase))
            {
                // expected label yyyy-MM
                var parts = label.Split('-', StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length != 2 || !int.TryParse(parts[0], out var y) || !int.TryParse(parts[1], out var m))
                    return BadRequest("Invalid label for monthly period. Expected yyyy-MM");

                q = q.Where(x => x.Date.Year == y && x.Date.Month == m);
            }
            else if (period.Equals("yearly", StringComparison.OrdinalIgnoreCase))
            {
                if (!int.TryParse(label, out var y))
                    return BadRequest("Invalid label for yearly period. Expected yyyy");

                q = q.Where(x => x.Date.Year == y);
            }
            else
            {
                return BadRequest("Unknown period");
            }

            var entries = await q
                .OrderBy(e => e.CreatedDatetime)
                .Include(e => e.Terminal)
                .Include(e => e.User)
                .Select(e => new
                {
                    e.QueueNo,
                    e.CreatedDatetime,
                    e.StartTime,
                    e.Endtime,
                    e.Status,
                    TerminalName = e.Terminal.Name,
                    e.TerminalId,
                    UserName = e.User != null ? e.User.Username : null,
                    UserFullName = e.User != null ? $"{e.User.Firstname} {e.User.Lastname}".Trim() : null,
                    e.UserId
                })
                .ToListAsync();

            // compute duration server-side as hh:mm:ss if both times present
            var result = entries.Select(e => new
            {
                queueNo = e.QueueNo,
                created = e.CreatedDatetime.HasValue ? e.CreatedDatetime.Value.ToString("yyyy-MM-dd HH:mm:ss") : "",
                start = e.StartTime.HasValue ? e.StartTime.Value.ToString("yyyy-MM-dd HH:mm:ss") : "",
                end = e.Endtime.HasValue ? e.Endtime.Value.ToString("yyyy-MM-dd HH:mm:ss") : "",
                status = e.Status ?? "",
                terminalName = e.TerminalName ?? "Unassigned",
                userName = e.UserName ?? "Unassigned",
                userFullName = e.UserFullName ?? "Unassigned",
                duration = (e.StartTime.HasValue && e.Endtime.HasValue) ? (e.Endtime.Value - e.StartTime.Value).ToString(@"hh\:mm\:ss") : ""
            });

            return Ok(result);
        }

        // GET: Reports/ExportDetailsCsv
        [HttpGet]
        [Route("[controller]/ExportDetailsCsv")]
        public async Task<IActionResult> ExportDetailsCsv(
            string period = "daily",
            int? terminalId = null,
            int? userId = null,
            string? label = null)
        {
            if (string.IsNullOrWhiteSpace(label))
                return BadRequest("label is required");

            var detailsResult = (await GetQueueDetailsApi(period, terminalId, userId, label) as OkObjectResult)?.Value;

            if (detailsResult == null)
                return BadRequest("No data");

            var items = (IEnumerable<dynamic>)detailsResult;

            var sb = new StringBuilder();

            // header
            sb.AppendLine("\"Queue No\",\"Terminal Name\",\"User\",\"Full Name\",\"CreatedDate\",\"Start\",\"End\",\"Status\",\"Duration\"");

            // rows
            foreach (var it in items)
            {
                var queueNo = (string)(it.queueNo ?? "");
                var terminalName = (string)(it.terminalName ?? "");
                var userName = (string)(it.userName ?? "");
                var userFullName = (string)(it.userFullName ?? "");
                var created = (string)(it.created ?? "");
                var start = (string)(it.start ?? "");
                var end = (string)(it.end ?? "");
                var status = (string)(it.status ?? "");
                var duration = (string)(it.duration ?? "");

                sb.AppendLine($"\"{EscapeCsv(queueNo)}\",\"{EscapeCsv(terminalName)}\",\"{EscapeCsv(userName)}\",\"{EscapeCsv(userFullName)}\",\"{EscapeCsv(created)}\",\"{EscapeCsv(start)}\",\"{EscapeCsv(end)}\",\"{EscapeCsv(status)}\",\"{EscapeCsv(duration)}\"");
            }

            return File(Encoding.UTF8.GetBytes(sb.ToString()), "text/csv", $"queue-details-{DateTime.Now:yyyyMMdd-HHmmss}.csv");
        }

        // GET: Reports/ExportAggregatedCsv
        [HttpGet]
        [Route("[controller]/ExportAggregatedCsv")]
        public async Task<IActionResult> ExportAggregatedCsv(
            string period = "daily",
            int? terminalId = null,
            int? userId = null,
            string? start = null,
            string? end = null)
        {
            // reuse GetAggregatedApi logic by calling it internally
            var aggregatedResult = (await GetAggregatedApi(period, terminalId, userId, start, end) as OkObjectResult)?.Value;

            if (aggregatedResult == null)
                return BadRequest("No data");

            var items = (IEnumerable<dynamic>)aggregatedResult;

            // determine all statuses across rows to include columns
            var statusSet = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
            var rowsList = new List<(int? terminalId, string terminalName, int? userId, string userName, string userFullName, string label, int count, IDictionary<string, int> statusCounts)>();

            foreach (var it in items)
            {
                IDictionary<string, int> sc = null;
                try
                {
                    sc = (IDictionary<string, int>)it.statusCounts;
                }
                catch
                {
                    // if dynamic mapping isn't IDictionary<string,int> attempt to convert
                    sc = new Dictionary<string, int>();
                    if (it.statusCounts != null)
                    {
                        foreach (var kv in (IEnumerable<KeyValuePair<string, object>>)it.statusCounts)
                        {
                            if (kv.Value is int vi) sc[kv.Key] = vi;
                            else if (int.TryParse(kv.Value?.ToString(), out var p)) sc[kv.Key] = p;
                        }
                    }
                }

                if (sc != null)
                {
                    foreach (var s in sc.Keys) statusSet.Add(s ?? "Unassigned");
                }

                rowsList.Add((
                    (int?)it.terminalId, 
                    (string)(it.terminalName ?? ""), 
                    (int?)it.userId, 
                    (string)(it.userName ?? ""),
                    (string)(it.userFullName ?? ""),
                    (string)it.label, 
                    (int)it.count, 
                    sc ?? new Dictionary<string, int>()
                ));
            }

            var sb = new StringBuilder();

            // header
            var headers = new List<string> { "TerminalId", "TerminalName", "UserId", "UserName", "UserFullName", "CreatedDate", "Count" };
            headers.AddRange(statusSet);
            sb.AppendLine(string.Join(",", headers.Select(h => $"\"{h}\"")));

            // rows
            foreach (var row in rowsList)
            {
                var cols = new List<string>
                {
                    $"\"{EscapeCsv(row.terminalId?.ToString() ?? "")}\"",
                    $"\"{EscapeCsv(row.terminalName)}\"",
                    $"\"{EscapeCsv(row.userId?.ToString() ?? "")}\"",
                    $"\"{EscapeCsv(row.userName)}\"",
                    $"\"{EscapeCsv(row.userFullName)}\"",
                    $"\"{EscapeCsv(row.label)}\"",
                    row.count.ToString()
                };

                foreach (var status in statusSet)
                {
                    var v = row.statusCounts.ContainsKey(status) ? row.statusCounts[status] : 0;
                    cols.Add(v.ToString());
                }

                sb.AppendLine(string.Join(",", cols));
            }

            return File(Encoding.UTF8.GetBytes(sb.ToString()), "text/csv", $"queue-report-{DateTime.Now:yyyyMMdd-HHmmss}.csv");
        }

        private static string EscapeCsv(string value)
        {
            if (string.IsNullOrEmpty(value))
                return string.Empty;
            return value.Replace("\"", "\"\"");
        }
    }
}
