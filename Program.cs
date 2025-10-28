using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using ScottPlot;

class TimeEntry
{
    public string EmployeeName { get; set; } = string.Empty;
    public DateTime StarTimeUtc { get; set; }
    public DateTime EndTimeUtc { get; set; }
}

class Program
{
    static async Task Main()
    {
        string url = "https://rc-vault-fap-live-1.azurewebsites.net/api/gettimeentries?code=vO17RnE8vuzXzPJo5eaLLjXjmRW07TzZVhFQVNfB7ljxvCvtjxVcg==";
        string json;

        try
        {
            using var client = new HttpClient();
            var response = await client.GetAsync(url);

            if (!response.IsSuccessStatusCode)
            {
                Console.WriteLine($"⚠️ API returned {response.StatusCode}. Using local data.json instead...");
                json = await File.ReadAllTextAsync("data.json");
            }
            else
            {
                json = await response.Content.ReadAsStringAsync();
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"⚠️ Could not reach API. Using local data.json instead. ({ex.Message})");
            json = await File.ReadAllTextAsync("data.json");
        }

        var entries = JsonSerializer.Deserialize<List<TimeEntry>>(json) ?? new List<TimeEntry>();

        var employeeData = entries
            .GroupBy(e => e.EmployeeName)
            .Select(g => new
            {
                Name = g.Key,
                TotalHours = g.Sum(x => (x.EndTimeUtc - x.StarTimeUtc).TotalHours)
            })
            .OrderByDescending(x => x.TotalHours)
            .ToList();

        string html = "<html><head><style>" +
                      "table { border-collapse: collapse; width: 60%; margin: 20px auto; }" +
                      "th, td { border: 1px solid #ccc; padding: 8px; text-align: left; }" +
                      "tr.low-hours { background-color: #f8d7da; }" +
                      "h2 { text-align: center; }" +
                      "</style></head><body>" +
                      "<h2>Employee Total Hours</h2>" +
                      "<table><tr><th>Name</th><th>Total Hours</th></tr>";

        foreach (var emp in employeeData)
        {
            string rowClass = emp.TotalHours < 100 ? " class='low-hours'" : "";
            html += $"<tr{rowClass}><td>{emp.Name}</td><td>{emp.TotalHours:F2}</td></tr>";
        }

        html += "</table></body></html>";

        await File.WriteAllTextAsync("EmployeeHours.html", html);
        Console.WriteLine("✅ HTML file created: EmployeeHours.html");

        var plt = new ScottPlot.Plot(600, 400);

        double[] values = employeeData.Select(e => e.TotalHours).ToArray();
        string[] labels = employeeData.Select(e => e.Name).ToArray();

        var pie = plt.AddPie(values);
        pie.SliceLabels = labels;
        pie.ShowPercentages = true;
        pie.ShowLabels = true;
        pie.DonutSize = 0.4;

        plt.Title("Total Time Worked by Employee");
        plt.SaveFig("EmployeePieChart.png");

        Console.WriteLine("✅ Pie chart saved: EmployeePieChart.png");
    }
}
