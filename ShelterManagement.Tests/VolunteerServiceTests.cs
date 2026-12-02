using System.Text.Json;
using ShelterManagement.App.Models;
using ShelterManagement.App.Services;

namespace ShelterManagement.Tests;

public class VolunteerServiceTests
{
    
    private static readonly DateTime Now = new DateTime(2026, 1, 1, 9, 0, 0);
    // csütörtök
    private static readonly DateTime Thursday9 = new DateTime(2026, 12, 3, 9, 0, 0);
    private const string TestFileName="funkcio";

    private static ShelterData CreateData()
    {
        ShelterData data = new ShelterData();
        data.Animals.Add(new Animal { Id = 1, Name = "TESZT1", Species = "kutya" });

        Volunteer v1 = new Volunteer { Id = 1, Name = "Volunteer 1" };
        v1.Skills.Add("kutyasétáltatás");
        v1.Skills.Add("etetés");
        v1.Availabilities.Add(new Availability { Day = "csütörtök", From = "09:00", To = "17:00" });
        data.Volunteers.Add(v1);

        Volunteer v2 = new Volunteer { Id = 2, Name = "Volunteer 2" };
        v2.Skills.Add("etetés");
        v2.Availabilities.Add(new Availability { Day = "csütörtök", From = "09:00", To = "17:00" });
        data.Volunteers.Add(v2);

        return data;
    }

    private static VolunteerService CreateService(ShelterData data)
    {
        return new VolunteerService(data, Now);
    }

    //exception ellenőrzés segítő a service függvényekhez
    private static Exception? TryCall(VolunteerService? service, string op, params object?[] args)
{
    try
    {
        switch (op)
        {
            case "Create":
                service!.CreateTask((string)args[0]!, (DateTime)args[1]!, (int)args[2]!, (int?)args[3], (int)args[4]!);
                break;
            case "Add":
                service!.AddAvailability((int)args[0]!, (string)args[1]!, (string)args[2]!, (string)args[3]!);
                break;
            case "Apply":
                service!.ApplyForTask((int)args[0]!, (int)args[1]!);
                break;
            case "Accept":
                service!.AcceptApplication((int)args[0]!);
                break;
            case "Reject":
                service!.RejectApplication((int)args[0]!);
                break;
            case "Record":
                service!.RecordParticipation((int)args[0]!, (List<int>)args[1]!);
                break;
            case "Load":
                DataLoader.LoadAndValidate((string)args[0]!);
                break;
        }
        return null;
    }
    catch (Exception ex)
    {
        return ex;
    }
}

    //Task-ok

    [Fact]
    public void CreateTask_Valid()
    {
        ShelterData data = CreateData();
        VolunteerService service = CreateService(data);

        VolunteerTask task = service.CreateTask("etetés", Thursday9, 60, 1, 2);

        Assert.Equal(1,data.Tasks.Count);
        Assert.Equal(1, task.Id);
        Assert.Equal(2, task.RequiredVolunteers);
    }

    [Fact]
    public void CreateTask_InvalidTime()
    {
        VolunteerService service = CreateService(CreateData());
        Exception? ex = TryCall(service, "Create", "etetés", Now.AddHours(-1), 60, null, 1);
        Assert.IsType<ArgumentException>(ex);
    }

    [Fact]
    public void CreateTask_InvalidType()
    {
        VolunteerService service = CreateService(CreateData());
        Exception? ex = TryCall(service, "Create", "repülés", Thursday9, 60, null, 1);
        Assert.IsType<ArgumentException>(ex);
    }

    [Fact]
    public void CreateTask_InvalidAnimal()
    {
        VolunteerService service = CreateService(CreateData());
        Exception? ex = TryCall(service, "Create", "etetés", Thursday9, 60, 99, 1);
        Assert.IsType<KeyNotFoundException>(ex);
    }

    [Fact]
    public void CreateTask_InvalidVoluntnum()
    {
        VolunteerService service = CreateService(CreateData());
        Exception? ex = TryCall(service, "Create", "etetés", Thursday9, 60, null, 0);
        Assert.IsType<ArgumentException>(ex);
    }

    [Fact]
    public void CreateTask_InvalidLength()
    {
        VolunteerService service = CreateService(CreateData());
        Exception? ex = TryCall(service, "Create", "etetés", Thursday9, -5, null, 1);
        Assert.IsType<ArgumentException>(ex);
    }

    //  Elerhetoseg

    [Fact]
    public void AddAvailability_InvalidDay()
    {
        VolunteerService service = CreateService(CreateData());
        Exception? ex = TryCall(service, "Add", 1, "holnap", "08:00", "10:00");
        Assert.IsType<ArgumentException>(ex);
    }

    [Fact]
    public void AddAvailability_InvalidStartEnd()
    {
        VolunteerService service = CreateService(CreateData());
        AException? ex = TryCall(service, "Add", 1, "kedd", "12:00", "10:00");
        Assert.IsType<ArgumentException>(ex);
    }

    // Jelentkezes

    [Fact]
    public void ApplyForTask_Valid()
    {
        ShelterData data = CreateData();
        VolunteerService service = CreateService(data);
        VolunteerTask task = service.CreateTask("etetés", Thursday9, 60, null, 2);

        VolunteerApplication application = service.ApplyForTask(1, task.Id);

        Assert.Equal(VolunteerService.StatusPending, application.Status);
        Assert.Single(data.VolunteerApplications);
    }

    [Fact]
    public void ApplyForTask_Twice_Throws()
    {
        VolunteerService service = CreateService(CreateData());
        VolunteerTask task = service.CreateTask("etetés", Thursday9, 60, null, 2);
        service.ApplyForTask(1, task.Id);

        Exception? ex = TryCall(service, "Apply", 1, task.Id);
        Assert.IsType<InvalidOperationException>(ex);
    }

    [Fact]
    public void ApplyForTask_InvalidNoSkillForTask()
    {
        VolunteerService service = CreateService(CreateData());
        VolunteerTask task = service.CreateTask("takarítás", Thursday9, 60, null, 1);

        Exception? ex = TryCall(service, "Apply", 1, task.Id);
        Assert.IsType<InvalidOperationException>(ex);
    }

    [Fact]
    public void ApplyForTask_InvalidAvailability()
    {
        VolunteerService service = CreateService(CreateData());
        // pentek de az onkentes csak csütörtökön van
        VolunteerTask task = service.CreateTask("etetés", new DateTime(2026, 12, 4, 10, 0, 0), 60, null, 1);

        Exception? ex = TryCall(service, "Apply", 1, task.Id);
        Assert.IsType<InvalidOperationException>(ex);
    }

    [Fact]
    public void ApplyForTask_InvalidVolunteer()
    {
        VolunteerService service = CreateService(CreateData());
        VolunteerTask task = service.CreateTask("etetés", Thursday9, 60, null, 1);

        Exception? ex = TryCall(service, "Apply", 99, task.Id);
        Assert.IsType<KeyNotFoundException>(ex);
    }

    [Fact]
    public void ApplyForTask_InvalidOverlap()
    {
        VolunteerService service = CreateService(CreateData());
        VolunteerTask first = service.CreateTask("etetés", Thursday9, 60, null, 1);
        VolunteerTask second = service.CreateTask("etetés", Thursday9.AddMinutes(30), 60, null, 1);

        VolunteerApplication application = service.ApplyForTask(1, first.Id);
        service.AcceptApplication(application.Id);

        Exception? ex = TryCall(service, "Apply", 1, second.Id);
        Assert.IsType<InvalidOperationException>(ex);
    }

    // --- Elbiralas ---

    [Fact]
    public void AcceptApplication_Valid()
    {
        ShelterData data = CreateData();
        VolunteerService service = CreateService(data);
        VolunteerTask task = service.CreateTask("etetés", Thursday9, 60, null, 1);
        VolunteerApplication application = service.ApplyForTask(1, task.Id);

        service.AcceptApplication(application.Id);

        Assert.Equal(VolunteerService.StatusAccepted, application.Status);
        Assert.Contains(1, task.AssignedVolunteerIds);
    }

    [Fact]
    public void AcceptApplication_InvalidTaskFull()
    {
        VolunteerService service = CreateService(CreateData());
        VolunteerTask task = service.CreateTask("etetés", Thursday9, 60, null, 1);
        VolunteerApplication a1 = service.ApplyForTask(1, task.Id);
        VolunteerApplication a2 = service.ApplyForTask(2, task.Id);
        service.AcceptApplication(a1.Id);

        Exception? ex = TryCall(service, "Accept", a2.Id);
        Assert.IsType<InvalidOperationException>(ex);
    }

    [Fact]
    public void RejectApplication_InvalidAlrAccepted()
    {
        VolunteerService service = CreateService(CreateData());
        VolunteerTask task = service.CreateTask("etetés", Thursday9, 60, null, 1);
        VolunteerApplication application = service.ApplyForTask(1, task.Id);
        service.AcceptApplication(application.Id);

        Exception? ex = TryCall(service, "Reject", application.Id);
        Assert.IsType<InvalidOperationException>(ex);
    }

    [Fact]
    public void GetAvailableTasks_FiltersBySkillAndAvailability()
    {
        VolunteerService service = CreateService(CreateData());
        service.CreateTask("etetés", Thursday9, 60, null, 1);                                      // jo
        service.CreateTask("takarítás", Thursday9, 60, null, 1);                                   // nem vallalt tipus
        service.CreateTask("etetés", new DateTime(2026, 12, 4, 10, 0, 0), 60, null, 1);              // pentek, nem er ra

        List<VolunteerTask> result = service.GetAvailableTasks(1);

        Assert.Single(result);
        Assert.Equal("etetés", result[0].Type);
    }

    // Reszvetel 

    [Fact]
    public void RecordParticipation_InvalidStart()
    {
        VolunteerService service = CreateService(CreateData());
        VolunteerTask task = service.CreateTask("etetés", Thursday9, 60, null, 1);

        Exception? ex = TryCall(service, "Record", task.Id, new List<int>());
        Assert.IsType<InvalidOperationException>(ex);
    }

    [Fact]
    public void RecordParticipation_InvalidVolunteer()
    {
        ShelterData data = CreateData();
        VolunteerService service = new VolunteerService(data, Thursday9.AddHours(2));
        VolunteerTask task = new VolunteerTask { Id = 1, Type = "etetés", StartTime = Thursday9, DurationMinutes = 60, RequiredVolunteers = 1 };
        data.Tasks.Add(task);

        Exception? ex = TryCall(service, "Record", 1, new List<int> { 2 });
        Assert.IsType<ArgumentException>(ex);
    }

    [Fact]
    public void RecordParticipation_Valid()
    {
        ShelterData data = CreateData();
        VolunteerService service = new VolunteerService(data, Thursday9.AddHours(2));
        VolunteerTask task = new VolunteerTask { Id = 1, Type = "etetés", StartTime = Thursday9, DurationMinutes = 60, RequiredVolunteers = 2 };
        task.AssignedVolunteerIds.AddRange(new[] { 1, 2 });
        data.Tasks.Add(task);

        service.RecordParticipation(1, new List<int> { 1 });

        Assert.True(task.Completed);
        List<VolunteerActivity> top = new AdminService(data).GetMostActiveVolunteers();
        Assert.Equal(1, top[0].Volunteer.Id);
        Assert.Equal(1, top[0].CompletedTasksCount);
        Assert.Equal(0, top[1].CompletedTasksCount);
    }












    // --- Adatbetoltes (DataLoader) ---

    public static string WriteJson(object content, string name)
    {
        string path = Path.Combine(Path.GetTempPath(), $"shelter_test_{name}.json");
        File.WriteAllText(path, JsonSerializer.Serialize(content));
        return path;
    }

    [Fact]
    public void DataLoader_ValidVolunteerData_Loads()
    {
        string path = WriteJson(new
        {
            volunteers = new[] { new { id = 1, name = "Teszt Elek", skills = new[] { "etetés" } } },
            tasks = new[] { new { id = 1, type = "etetés", startTime = "2026-12-03T10:00:00", durationMinutes = 60, requiredVolunteers = 1 } }
        }, TestFileName);

        ShelterData data = DataLoader.LoadAndValidate(path);

        Assert.Single(data.Volunteers);
        Assert.Single(data.Tasks);
        File.Delete(path);
    }

    [Fact]
    public void DataLoader_TaskWithUnknownAnimal_Throws()
    {
        string path = WriteJson(new
        {
            tasks = new[] { new { id = 1, type = "etetés", startTime = "2026-12-03T10:00:00", durationMinutes = 60, requiredVolunteers = 1, animalId = 77 } }
        },TestFileName);

        Assert.Throws<InvalidOperationException>(() => DataLoader.LoadAndValidate(path));
        File.Delete(path);
    }

    [Fact]
    public void DataLoader_TooManyAssignedVolunteers_Throws()
    {
        string path = WriteJson(new
        {
            volunteers = new[]
            {
                new { id = 1, name = "A", skills = new[] { "etetés" } },
                new { id = 2, name = "B", skills = new[] { "etetés" } }
            },
            tasks = new[] { new { id = 1, type = "etetés", startTime = "2026-12-03T10:00:00", durationMinutes = 60, requiredVolunteers = 1, assignedVolunteerIds = new[] { 1, 2 } } }
        }, TestFileName);

        Assert.Throws<InvalidOperationException>(() => DataLoader.LoadAndValidate(path));
        File.Delete(path);
    }

    [Fact]
    public void DataLoader_OverlappingAssignedTasks_Throws()
    {
        string path = WriteJson(new
        {
            volunteers = new[] { new { id = 1, name = "A", skills = new[] { "etetés" } } },
            tasks = new[]
            {
                new { id = 1, type = "etetés", startTime = "2026-12-03T10:00:00", durationMinutes = 60, requiredVolunteers = 1, assignedVolunteerIds = new[] { 1 } },
                new { id = 2, type = "etetés", startTime = "2026-12-03T10:30:00", durationMinutes = 60, requiredVolunteers = 1, assignedVolunteerIds = new[] { 1 } }
            }
        },TestFileName);

        Assert.Throws<InvalidOperationException>(() => DataLoader.LoadAndValidate(path));
        File.Delete(path);
    }

    [Fact]
    public void DataLoader_ApplicationToUnknownTask_Throws()
    {
        string path = WriteJson(new
        {
            volunteers = new[] { new { id = 1, name = "A", skills = new[] { "etetés" } } },
            volunteerApplications = new[] { new { id = 1, volunteerId = 1, taskId = 55, applicationDate = "2026-11-20T10:00:00", status = "elbírálás alatt" } }
        },TestFileName);

        Assert.Throws<InvalidOperationException>(() => DataLoader.LoadAndValidate(path));
        File.Delete(path);
    }
}
