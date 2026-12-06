using System.Diagnostics;
using System.Reflection.Metadata;
using System.Text.Json;
using System.Xml.Linq;
using ShelterManagement.App.Models;
using ShelterManagement.App.Services;

namespace ShelterManagement.Tests;

// terheles teszt (nagy adat load)
public class VolunteerLoadTests
{
    private const int VolunteerCount = 2000;
    private const int TaskCount = 5000;
    [Fact]
    public void LoadLargeData()
    {
        ShelterData big = new ShelterData();
        DateTime baseTime = new DateTime(2026, 1, 1, 0, 0, 0); //ev,honap,nap,ora,perc,sec

        for (int i = 1; i <= VolunteerCount; i++)
        {
            Volunteer v = new Volunteer { Id = i, Name = $"Önkéntes {i}" };
            v.Skills.Add("etetés");
            v.Availabilities.Add(new Availability { Day = "hétfő", From = "00:00", To = "23:59" });
            big.Volunteers.Add(v);
        }

        for (int i = 1; i <= TaskCount; i++)
        {
            VolunteerTask t = new VolunteerTask
            {
                Id = i,
                Type = "etetés",
                StartTime = baseTime.AddHours(i * 2), // 2 oras tavolsag hogy az 1 ó hossz ne legyen baj
                DurationMinutes = 60,
                RequiredVolunteers = 2
            };

            //task és volunteer összekötés
            t.AssignedVolunteerIds.Add(((i - 1) % VolunteerCount) + 1);

            big.Tasks.Add(t);
        }

        string path = Path.Combine(Path.GetTempPath(), $"shelter_test_{"terheles"}.json");
        File.WriteAllText(path, JsonSerializer.Serialize(big));

        ShelterData loaded = DataLoader.LoadAndValidate(path);
        List<VolunteerActivity> top = new AdminService(loaded).GetMostActiveVolunteers();
        File.Delete(path);

        Assert.Equal(VolunteerCount, loaded.Volunteers.Count);
        Assert.Equal(TaskCount, loaded.Tasks.Count);
        Assert.Equal(VolunteerCount, top.Count);
    }
}
