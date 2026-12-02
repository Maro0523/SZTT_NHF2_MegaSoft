using System;
using System.Collections.Generic;
using System.Globalization;
using ShelterManagement.App.Models;

namespace ShelterManagement.App.Services
{
	public class VolunteerService
	{
		public static readonly string[] TaskTypes = { "kutyasétáltatás", "etetés", "takarítás", "állatgondozás" };
		public static readonly string[] Days = { "hétfő", "kedd", "szerda", "csütörtök", "péntek", "szombat", "vasárnap" };

		public const string StatusPending = "elbírálás alatt";
		public const string StatusAccepted = "elfogadott";
		public const string StatusRejected = "elutasított";

		private readonly ShelterData _data;
		private readonly DateTime? _fixedNow;

		public VolunteerService(ShelterData data)
		{
			_data = data;
			_fixedNow = null;
		}

		// konstruktor a teszteleshez (megadhato a now)
		public VolunteerService(ShelterData data, DateTime fixedNow)
		{
			_data = data;
			_fixedNow = fixedNow;
		}

		private DateTime GetNow()
		{
			if (_fixedNow.HasValue)
			{
				return _fixedNow.Value;
			}
			return DateTime.Now;
		}

		// Statikus segedfuggvenyek

		public static string? NormalizeTaskType(string? type)
		{
			if (type == null)
			{
				return null;
			}

			string typec=type.Trim().ToLower();
			foreach (string t in TaskTypes)
			{
				if (t==typec)
				{
					return t;
				}
			}
			return null;
		}

		public static string? NormalizeDay(string? day)
		{
			if (day == null)
			{
				return null;
			}

			string dayc=day.Trim().ToLower();
			foreach (string d in Days)
			{
				if (d==dayc)
				{
					return d;
				}
			}
			return null;
		}

		public static bool TryParseTime(string? text, out TimeOnly time)
		{
			return TimeOnly.TryParse(text, out time);
		}

		public static bool TasksOverlap(VolunteerTask a, VolunteerTask b)
		{
			DateTime aEnd = a.StartTime.AddMinutes(a.DurationMinutes);
			DateTime bEnd = b.StartTime.AddMinutes(b.DurationMinutes);
			return a.StartTime < bEnd && b.StartTime < aEnd;
		}

		//  Onkentesek kezelese

		public List<Volunteer> GetAllVolunteers()
		{
			return _data.Volunteers;
		}

		public void AddAvailability(int volunteerId, string day, string from, string to)
		{
			Volunteer volunteer = GetVolunteerOrThrow(volunteerId);

			string? normalizedDay = NormalizeDay(day);
			if (normalizedDay == null)
			{
				throw new ArgumentException("Érvénytelen nap! Használható: hétfő, kedd, szerda, csütörtök, péntek, szombat, vasárnap.");
			}
			if (!TryParseTime(from, out TimeOnly fromTime) || !TryParseTime(to, out TimeOnly toTime))
			{
				throw new ArgumentException("Az időpontot ÓÓ:PP formátumban kell megadni (pl. 08:00)!");
			}
			if (fromTime >= toTime)
			{
				throw new ArgumentException("A kezdési időpontnak korábbinak kell lennie, mint a záró időpont!");
			}

			Availability availability = new Availability();
			availability.Day = normalizedDay;
			availability.From = from;
			availability.To = to;
			volunteer.Availabilities.Add(availability);
		}

		public void ClearAvailability(int volunteerId)
		{
			Volunteer volunteer = GetVolunteerOrThrow(volunteerId);
			volunteer.Availabilities.Clear();
		}

		public void SetSkills(int volunteerId, List<string> skills)
		{
			Volunteer volunteer = GetVolunteerOrThrow(volunteerId);

			if (skills == null || skills.Count == 0)
			{
				throw new ArgumentException("Legalább egy fajtát meg kell adni!");
			}

			List<string> normalizedSkills = new List<string>();
			foreach (string skill in skills)
			{
				string? normalized = NormalizeTaskType(skill);
				if (normalized == null)
				{
					throw new ArgumentException($"Ismeretlen feladattípus: {skill}");
				}
				if (!normalizedSkills.Contains(normalized))
				{
					normalizedSkills.Add(normalized);
				}
			}

			volunteer.Skills = normalizedSkills;
		}
		public void RemoveAvailability(int volunteerId, int number)
		{
			Volunteer volunteer = GetVolunteerOrThrow(volunteerId);

			if (number < 1 || number > volunteer.Availabilities.Count)
			{
				throw new ArgumentException("Nincs ilyen sorszámú időszak!");
			}

			volunteer.Availabilities.RemoveAt(number - 1);
		}

		//  Feladatok kezelese (gondozoval)

		public List<VolunteerTask> GetAllTasks()
		{
			List<VolunteerTask> result = new List<VolunteerTask>(_data.Tasks);
			SortTasksByStartTime(result);
			return result;
		}

		public VolunteerTask CreateTask(string type, DateTime startTime, int durationMinutes, int? animalId, int requiredVolunteers)
		{
			string? normalizedType = NormalizeTaskType(type);
			if (normalizedType == null)
			{
				throw new ArgumentException("Érvénytelen feladattípus! Használható: kutyasétáltatás, etetés, takarítás, állatgondozás.");
			}
			if (startTime < GetNow())
			{
				throw new ArgumentException("A feladat időpontja nem lehet a múltban!");
			}
			if (durationMinutes <= 0)
			{
				throw new ArgumentException("A várható időtartamnak 0-nál nagyobbnak kell lennie!");
			}
			if (requiredVolunteers < 1)
			{
				throw new ArgumentException("Legalább egy önkéntes szükséges a feladathoz!");
			}
			if (animalId.HasValue && FindAnimalById(animalId.Value) == null)
			{
				throw new KeyNotFoundException($"Nem található állat ezzel az azonosítóval: {animalId.Value}");
			}

			int maxId = 0;
			foreach (var t in _data.Tasks)
			{
				if (t.Id > maxId)
				{
					maxId = t.Id;
				}
			}

			VolunteerTask task = new VolunteerTask();
			task.Id = maxId + 1;
			task.Type = normalizedType;
			task.StartTime = startTime;
			task.DurationMinutes = durationMinutes;
			task.AnimalId = animalId;
			task.RequiredVolunteers = requiredVolunteers;

			_data.Tasks.Add(task);
			return task;
		}

		// Jelentkezes (onkentes szereppel)

		public List<VolunteerTask> GetAvailableTasks(int volunteerId)
		{
			Volunteer volunteer = GetVolunteerOrThrow(volunteerId);

			List<VolunteerTask> result = new List<VolunteerTask>();
			foreach (var task in _data.Tasks)
			{
				if (GetIneligibilityReason(volunteer, task) == null)
				{
					result.Add(task);
				}
			}
			SortTasksByStartTime(result);
			return result;
		}

		public VolunteerApplication ApplyForTask(int volunteerId, int taskId)
		{
			Volunteer volunteer = GetVolunteerOrThrow(volunteerId);
			VolunteerTask task = GetTaskOrThrow(taskId);

			string? reason = GetIneligibilityReason(volunteer, task);
			if (reason != null)
			{
				throw new InvalidOperationException(reason);
			}

			int maxId = 0;
			foreach (var a in _data.VolunteerApplications)
			{
				if (a.Id > maxId)
				{
					maxId = a.Id;
				}
			}

			VolunteerApplication application = new VolunteerApplication();
			application.Id = maxId + 1;
			application.VolunteerId = volunteerId;
			application.TaskId = taskId;
			application.ApplicationDate = GetNow();
			application.Status = StatusPending;

			_data.VolunteerApplications.Add(application);
			return application;
		}

		public List<VolunteerApplication> GetApplicationsOfVolunteer(int volunteerId)
		{
			List<VolunteerApplication> result = new List<VolunteerApplication>();
			foreach (var a in _data.VolunteerApplications)
			{
				if (a.VolunteerId == volunteerId)
				{
					result.Add(a);
				}
			}
			return result;
		}

		//  Jelentkezesek kezelese (gondozo szerepben) 

		public List<VolunteerApplication> GetPendingApplications()
		{
			List<VolunteerApplication> result = new List<VolunteerApplication>();
			foreach (var a in _data.VolunteerApplications)
			{
				if (a.Status == StatusPending)
				{
					result.Add(a);
				}
			}
			return result;
		}

		public void AcceptApplication(int applicationId)
		{
			VolunteerApplication application = GetApplicationOrThrow(applicationId);
			if (application.Status != StatusPending)
			{
				throw new InvalidOperationException("Már lezárt jelentkezés nem fogadható el!");
			}

			VolunteerTask task = GetTaskOrThrow(application.TaskId);
			if (task.StartTime <= GetNow() || task.Completed)
			{
				throw new InvalidOperationException("A feladat már elkezdődött vagy lezárult!");
			}
			if (task.AssignedVolunteerIds.Count >= task.RequiredVolunteers)
			{
				throw new InvalidOperationException("A feladathoz már minden szükséges önkéntes ki van osztva!");
			}
			if (HasOverlappingCommitment(application.VolunteerId, task))
			{
				throw new InvalidOperationException("Az önkéntesnek ezzel egy időben már elfogadott feladata van!");
			}

			application.Status = StatusAccepted;
			task.AssignedVolunteerIds.Add(application.VolunteerId);
		}

		public void RejectApplication(int applicationId)
		{
			VolunteerApplication application = GetApplicationOrThrow(applicationId);
			if (application.Status != StatusPending)
			{
				throw new InvalidOperationException("Már lezárt jelentkezés nem utasítható el!");
			}
			application.Status = StatusRejected;
		}

		public void RecordParticipation(int taskId, List<int> attendedVolunteerIds)
		{
			VolunteerTask task = GetTaskOrThrow(taskId);

			if (task.Completed)
			{
				throw new InvalidOperationException("A felada már végetért!");
			}
			if (task.StartTime > GetNow())
			{
				throw new InvalidOperationException("A feladat még nem kezdődött el!");
			}

			List<int> attended = new List<int>();
			foreach (int id in attendedVolunteerIds)
			{
				if (!task.AssignedVolunteerIds.Contains(id))
				{
					throw new ArgumentException($"A(z) {id} azonosítójú önkéntes nincs kiosztva a feladatra!");
				}
				if (!attended.Contains(id))
				{
					attended.Add(id);
				}
			}

			task.AttendedVolunteerIds = attended;
			task.Completed = true;
		}

		public List<VolunteerHistoryItem> GetVolunteerHistory(int volunteerId)
		{
			GetVolunteerOrThrow(volunteerId);

			List<VolunteerHistoryItem> result = new List<VolunteerHistoryItem>();
			foreach (var task in _data.Tasks)
			{
				if (task.Completed && task.AssignedVolunteerIds.Contains(volunteerId))
				{
					VolunteerHistoryItem item = new VolunteerHistoryItem();
					item.Task = task;
					item.Attended = task.AttendedVolunteerIds.Contains(volunteerId);
					result.Add(item);
				}
			}
			SortHistoryByStartTime(result);
			return result;
		}

		//  privat segedfuggvenyek 


		private static void SortHistoryByStartTime(List<VolunteerHistoryItem> items)
		{
			for (int i = 0; i < items.Count - 1; i++)
			{
				for (int j = 0; j < items.Count - 1 - i; j++)
				{
					if (items[j].Task.StartTime > items[j + 1].Task.StartTime)
					{
						VolunteerHistoryItem temp = items[j];
						items[j] = items[j + 1];
						items[j + 1] = temp;
					}
				}
			}
		}
		private static void SortTasksByStartTime(List<VolunteerTask> tasks)
		{
			for (int i = 0; i < tasks.Count - 1; i++)
			{
				for (int j = 0; j < tasks.Count - 1 - i; j++)
				{
					if (tasks[j].StartTime > tasks[j + 1].StartTime)
					{
						VolunteerTask temp = tasks[j];
						tasks[j] = tasks[j + 1];
						tasks[j + 1] = temp;
					}
				}
			}
		}

		private string? GetIneligibilityReason(Volunteer volunteer, VolunteerTask task)
		{
			if (task.Completed || task.StartTime <= GetNow())
			{
				return "A feladat már elkezdődött vagy lezárult!";
			}
			foreach (var a in GetApplicationsOfVolunteer(volunteer.Id))
			{
				if (a.TaskId == task.Id)
				{
					return "Erre a feladatra már jelentkeztél!";
				}
			}
			if (task.AssignedVolunteerIds.Count >= task.RequiredVolunteers)
			{
				return "A feladathoz már nincs szabad hely!";
			}
			if (!volunteer.Skills.Contains(task.Type))
			{
				return "Ezt a feladattípust nem tudod elvégezni!";
			}
			if (!IsWithinAvailability(volunteer, task))
			{
				return "A feladat időpontja nem esik bele a megadott elérhetőségedbe!";
			}
			if (HasOverlappingCommitment(volunteer.Id, task))
			{
				return "Időben átfedő, már elfogadott feladatod van!";
			}
			return null;
		}

		private bool IsWithinAvailability(Volunteer volunteer, VolunteerTask task)
		{
			DateTime end = task.StartTime.AddMinutes(task.DurationMinutes);
			if (end.Date != task.StartTime.Date)
			{
				return false;
			}

			string day = "";
			switch (task.StartTime.DayOfWeek)
			{
				case DayOfWeek.Monday:
					day = "hétfő";
					break;
				case DayOfWeek.Tuesday:
					day = "kedd";
					break;
				case DayOfWeek.Wednesday:
					day = "szerda";
					break;
				case DayOfWeek.Thursday:
					day = "csütörtök";
					break;
				case DayOfWeek.Friday:
					day = "péntek";
					break;
				case DayOfWeek.Saturday:
					day = "szombat";
					break;
				case DayOfWeek.Sunday:
					day = "vasárnap";
					break;
			}
			TimeOnly startTime = TimeOnly.FromDateTime(task.StartTime);
			TimeOnly endTime = TimeOnly.FromDateTime(end);

			foreach (var a in volunteer.Availabilities)
			{
				if (NormalizeDay(a.Day) != day)
				{
					continue;
				}
				if (TryParseTime(a.From, out TimeOnly from) && TryParseTime(a.To, out TimeOnly to))
				{
					if (from <= startTime && endTime <= to)
					{
						return true;
					}
				}
			}
			return false;
		}

		private bool HasOverlappingCommitment(int volunteerId, VolunteerTask task)
		{
			foreach (var other in _data.Tasks)
			{
				if (other.Id != task.Id && other.AssignedVolunteerIds.Contains(volunteerId) && TasksOverlap(task, other))
				{
					return true;
				}
			}

			foreach (var a in GetApplicationsOfVolunteer(volunteerId))
			{
				if (a.Status != StatusAccepted || a.TaskId == task.Id)
				{
					continue;
				}
				VolunteerTask? other = FindTaskById(a.TaskId);
				if (other != null && TasksOverlap(task, other))
				{
					return true;
				}
			}
			return false;
		}

		public Volunteer? FindVolunteerById(int id)
		{
			foreach (var v in _data.Volunteers)
			{
				if (v.Id == id)
				{
					return v;
				}
			}
			return null;
		}

		public VolunteerTask? FindTaskById(int id)
		{
			foreach (var t in _data.Tasks)
			{
				if (t.Id == id)
				{
					return t;
				}
			}
			return null;
		}

		private Animal? FindAnimalById(int id)
		{
			foreach (var a in _data.Animals)
			{
				if (a.Id == id)
				{
					return a;
				}
			}
			return null;
		}

		private Volunteer GetVolunteerOrThrow(int id)
		{
			Volunteer? volunteer = FindVolunteerById(id);
			if (volunteer == null)
			{
				throw new KeyNotFoundException($"Nem található önkéntes ezzel az azonosítóval: {id}");
			}
			return volunteer;
		}

		private VolunteerTask GetTaskOrThrow(int id)
		{
			VolunteerTask? task = FindTaskById(id);
			if (task == null)
			{
				throw new KeyNotFoundException($"Nem található feladat ezzel az azonosítóval: {id}");
			}
			return task;
		}

		private VolunteerApplication GetApplicationOrThrow(int id)
		{
			foreach (var a in _data.VolunteerApplications)
			{
				if (a.Id == id)
				{
					return a;
				}
			}
			throw new KeyNotFoundException($"Nem található jelentkezés ezzel az azonosítóval: {id}");
		}
	}

	public class VolunteerHistoryItem
	{
		public VolunteerTask Task { get; set; } = new VolunteerTask();
		public bool Attended { get; set; }
	}


}
