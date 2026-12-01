using System;
using System.Collections.Generic;
using ShelterManagement.App.Models;
using ShelterManagement.App.Services;

namespace ShelterManagement.App.UI
{
	// A gondozo menuje onkentesekkel kapcsolatban
	public class CaretakerVolunteerMenu
	{
		private readonly ShelterData _data;
		private readonly VolunteerService _service;

		public CaretakerVolunteerMenu(ShelterData data)
		{
			_data = data;
			_service = new VolunteerService(data);
		}

		public void Run()
		{
			while (true)
			{
				Console.Clear();
				Console.WriteLine("--- ÖNKÉNTES FELADATOK KEZELÉSE ---");
				Console.WriteLine("1. Új feladat meghirdetése");
				Console.WriteLine("2. Feladatok listázása");
				Console.WriteLine("3. Jelentkezések elbírálása");
				Console.WriteLine("4. Tényleges részvétel rögzítése");
				Console.WriteLine("5. Önkéntes korábbi feladatai és részvétele");
				Console.WriteLine("0. Vissza a gondozói menübe");
				Console.Write("\nVálassz menüpontot: ");

				string? choice = Console.ReadLine();
				switch (choice)
				{
					case "1":
						CreateTask();
						break;
					case "2":
						ShowTasks();
						break;
					case "3":
						ReviewApplications();
						break;
					case "4":
						RecordParticipation();
						break;
					case "5":
						ShowVolunteerHistory();
						break;
					case "0":
						return;
					default:
						VolunteerDisplay.ShowError("Érvénytelen választás!");
						break;
				}
			}
		}

		private void CreateTask()
		{
			Console.Clear();
			Console.WriteLine("--- ÚJ FELADAT MEGHIRDETÉSE ---");
			Console.WriteLine($"Feladattípusok: {string.Join(", ", VolunteerService.TaskTypes)}");

			try
			{
				Console.Write("Típus: ");
				string type = VolunteerDisplay.ReadText();

				Console.Write("Időpont (ÉÉÉÉ-HH-NN ÓÓ:PP): ");
				if (!DateTime.TryParse(Console.ReadLine(), out DateTime startTime))
				{
					throw new ArgumentException("Érvénytelen dátum formátum!");
				}

				Console.Write("Várható időtartam (perc): ");
				if (!int.TryParse(Console.ReadLine(), out int duration))
				{
					throw new ArgumentException("Az időtartamot számként kell megadni!");
				}

				Console.Write("Érintett állat azonosítója (üresen hagyható): ");
				string animalInput = VolunteerDisplay.ReadText();
				int? animalId = null;
				if (!string.IsNullOrWhiteSpace(animalInput))
				{
					if (!int.TryParse(animalInput, out int parsedAnimalId))
					{
						throw new ArgumentException("Az állat azonosítóját számként kell megadni!");
					}
					animalId = parsedAnimalId;
				}

				Console.Write("Szükséges önkéntesek száma: ");
				if (!int.TryParse(Console.ReadLine(), out int required))
				{
					throw new ArgumentException("A létszámot számként kell megadni!");
				}

				VolunteerTask task = _service.CreateTask(type, startTime, duration, animalId, required);
				VolunteerDisplay.ShowSuccess($"A feladat meghirdetve (azonosító: {task.Id}).");
			}
			catch (Exception ex)
			{
				VolunteerDisplay.ShowError($"Hiba: {ex.Message}");
			}
		}

		private void ShowTasks()
		{
			Console.Clear();
			Console.WriteLine("--- MEGHIRDETETT FELADATOK ---");
			List<VolunteerTask> tasks = _service.GetAllTasks();

			if (tasks.Count == 0)
			{
				Console.WriteLine("Nincs meghirdetett feladat.");
			}
			else
			{
				foreach (var task in tasks)
				{
					Console.WriteLine(VolunteerDisplay.DescribeTask(task, _data));
				}
			}

			VolunteerDisplay.Pause();
		}

		private void ReviewApplications()
		{
			Console.Clear();
			Console.WriteLine("--- JELENTKEZÉSEK ELBÍRÁLÁSA ---");
			List<VolunteerApplication> pending = _service.GetPendingApplications();

			if (pending.Count == 0)
			{
				Console.WriteLine("Nincs elbírálásra váró jelentkezés.");
				VolunteerDisplay.Pause();
				return;
			}

			foreach (var a in pending)
			{
				string volunteerName = $"#{a.VolunteerId}";
				Volunteer? v = _service.FindVolunteerById(a.VolunteerId);
				if (v != null)
				{
					volunteerName = v.Name;
				}

				string taskText = $"feladat #{a.TaskId}";
				VolunteerTask? t = _service.FindTaskById(a.TaskId);
				if (t != null)
				{
					taskText = VolunteerDisplay.DescribeTask(t, _data);
				}
				Console.WriteLine($"({a.Id}) {volunteerName} - {taskText}");
			}

			Console.Write("\nAdd meg a jelentkezés azonosítóját (vagy 0 a visszalépéshez): ");
			if (!(int.TryParse(Console.ReadLine(), out int applicationId)) || applicationId == 0)
			{
				return;
			}

			Console.Write("1 = elfogadás, 2 = elutasítás: ");
			string? decision = Console.ReadLine();

			try
			{
				if (decision == "1")
				{
					_service.AcceptApplication(applicationId);
					VolunteerDisplay.ShowSuccess("A jelentkezés elfogadva.");
				}
				else if (decision == "2")
				{
					_service.RejectApplication(applicationId);
					VolunteerDisplay.ShowSuccess("A jelentkezés elutasítva.");
				}
				else
				{
					VolunteerDisplay.ShowError("Érvénytelen választás!");
				}
			}
			catch (Exception ex)
			{
				VolunteerDisplay.ShowError($"Hiba: {ex.Message}");
			}
		}

		private void RecordParticipation()
		{
			Console.Clear();
			Console.WriteLine("--- TÉNYLEGES RÉSZVÉTEL RÖGZÍTÉSE ---");

			bool any = false;
			foreach (var task in _service.GetAllTasks())
			{
				if (!task.Completed && task.StartTime <= DateTime.Now)
				{
					Console.WriteLine(VolunteerDisplay.DescribeTask(task, _data));
					any = true;
				}
			}

			if (!any)
			{
				Console.WriteLine("Nincs lezárható feladat.");
				VolunteerDisplay.Pause();
				return;
			}

			Console.Write("\nAdd meg a feladat azonosítóját (vagy 0 a visszalépéshez): ");
			if (!int.TryParse(Console.ReadLine(), out int taskId) || taskId == 0)
			{
				return;
			}

			VolunteerTask? selected = _service.FindTaskById(taskId);
			if (selected == null)
			{
				VolunteerDisplay.ShowError("Nincs ilyen azonosítójú feladat!");
				return;
			}

			Console.WriteLine("\nKiosztott önkéntesek:");
			foreach (int id in selected.AssignedVolunteerIds)
			{
				Volunteer? v = _service.FindVolunteerById(id);
				if (v != null)
				{
					Console.WriteLine($"[{v.Id}] {v.Name}");
				}
			}

			Console.Write("\nAkik részt vettek (azonosítók vesszővel elválasztva, üresen hagyva senki): ");
			string input = VolunteerDisplay.ReadText();

			List<int> attended = new List<int>();
			if (input.Trim() != "")
			{
				foreach (string part in input.Split(','))
				{
					if (!int.TryParse(part.Trim(), out int id))
					{
						VolunteerDisplay.ShowError($"Érvénytelen azonosító: {part}");
						return;
					}
					attended.Add(id);
				}
			}
			try
			{
				_service.RecordParticipation(taskId, attended);
				VolunteerDisplay.ShowSuccess("A részvétel rögzítve, a feladat lezárva.");
			}
			catch (Exception ex)
			{
				VolunteerDisplay.ShowError($"Hiba: {ex.Message}");
			}

		}

		private void ShowVolunteerHistory()
		{
			Console.Clear();
			Console.WriteLine("--- ÖNKÉNTES KORÁBBI FELADATAI ---");
			foreach (var v in _service.GetAllVolunteers())
			{
				Console.WriteLine($"[{v.Id}] {v.Name}");
			}

			Console.Write("\nAdd meg az önkéntes azonosítóját (vagy 0 a visszalépéshez): ");
			if (!int.TryParse(Console.ReadLine(), out int volunteerId) || volunteerId == 0)
			{
				return;
			}

			try
			{
				List<VolunteerHistoryItem> history = _service.GetVolunteerHistory(volunteerId);
				Console.WriteLine();
				if (history.Count == 0)
				{
					Console.WriteLine("Az önkéntesnek még nincs lezárt feladata.");
				}
				foreach (var item in history)
				{
					string attended = "";
					if (item.Attended)
					{
						attended = "részt vett";
					}
					else
					{
						attended = "nem vett részt";
					}
					Console.WriteLine($"{VolunteerDisplay.DescribeTask(item.Task, _data)} - {attended}");
				}
				VolunteerDisplay.Pause();
			}
			catch (Exception ex)
			{
				VolunteerDisplay.ShowError($"Hiba: {ex.Message}");
			}
		}
	}
}
