using System;
using System.Collections.Generic;
using ShelterManagement.App.Models;
using ShelterManagement.App.Services;

namespace ShelterManagement.App.UI
{
	public class VolunteerMenu
	{
		private readonly ShelterData _data;
		private readonly VolunteerService _service;
		private readonly Volunteer _volunteer;

		public VolunteerMenu(ShelterData data, Volunteer volunteer)
		{
			_data = data;
			_service = new VolunteerService(data);
			_volunteer = volunteer;
		}

		public void Run()
		{
			while (true)
			{
				Console.Clear();
				Console.WriteLine($"--- ÖNKÉNTES FELÜLET: {_volunteer.Name} ---");
				Console.WriteLine("1. Elérhető feladatok");
				Console.WriteLine("2. Jelentkezés feladatra");
				Console.WriteLine("3. Saját jelentkezéseim");
				Console.WriteLine("4. Elérhetőségem megadása");
				Console.WriteLine("5. Vállalt feladattípusok módosítása");
				Console.WriteLine("6. Korábbi feladataim és részvételem");
				Console.WriteLine("0. Vissza a főmenübe");
				Console.Write("\nVálassz menüpontot: ");

				string? choice = Console.ReadLine();
				switch (choice)
				{
					case "1":
						ShowAvailableTasks();
						break;
					case "2":
						ApplyForTask();
						break;
					case "3":
						ShowMyApplications();
						break;
					case "4":
						EditAvailability();
						break;
					case "5":
						EditSkills();
						break;
					case "6":
						ShowHistory();
						break;
					case "0":
						return;
					default:
						VolunteerDisplay.ShowError("Érvénytelen választás!");
						break;
				}
			}
		}

		private void ShowAvailableTasks()
		{
			Console.Clear();
			Console.WriteLine("--- ELÉRHETŐ FELADATOK ---");
			List<VolunteerTask> tasks = _service.GetAvailableTasks(_volunteer.Id);

			if (tasks.Count == 0)
			{
				Console.WriteLine("Jelenleg nincs elérhető feladat.");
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

		private void ApplyForTask()
		{
			Console.Clear();
			Console.WriteLine("--- JELENTKEZÉS FELADATRA ---");
			List<VolunteerTask> tasks = _service.GetAvailableTasks(_volunteer.Id);

			if (tasks.Count == 0)
			{
				Console.WriteLine("Jelenleg nincs a számodra elérhető feladat.");
				VolunteerDisplay.Pause();
				return;
			}

			foreach (var task in tasks)
			{
				Console.WriteLine(VolunteerDisplay.DescribeTask(task, _data));
			}

			Console.Write("\nAdd meg a feladat azonosítóját (vagy 0 a visszalépéshez): ");
			if (!int.TryParse(Console.ReadLine(), out int taskId) || taskId == 0)
			{
				return;
			}

			try
			{
				VolunteerApplication application = _service.ApplyForTask(_volunteer.Id, taskId);
				VolunteerDisplay.ShowSuccess($"Sikeres jelentkezés! (jelentkezés azonosító: {application.Id}, státusz: {application.Status})");
			}
			catch (Exception ex)
			{
				VolunteerDisplay.ShowError($"Hiba: {ex.Message}");
			}
		}

		private void ShowMyApplications()
		{
			Console.Clear();
			Console.WriteLine("--- SAJÁT JELENTKEZÉSEIM ---");
			List<VolunteerApplication> applications = _service.GetApplicationsOfVolunteer(_volunteer.Id);

			if (applications.Count == 0)
			{
				Console.WriteLine("Nincs aktív feladatra jelentkezésed.");
			}
			else
			{
				foreach (var a in applications)
				{
					string taskText="";
					VolunteerTask? t = _service.FindTaskById(a.TaskId);
					if (t != null)
					{
						taskText = VolunteerDisplay.DescribeTask(t, _data);
					}
					Console.WriteLine($"({a.Id}) {a.ApplicationDate:yyyy-MM-dd HH:mm} - {a.Status} - {taskText}");
				}
			}

			VolunteerDisplay.Pause();
		}

		private void EditAvailability()
		{
			Console.Clear();
			Console.WriteLine("--- ELÉRHETŐSÉG MEGADÁSA ---");
			Console.WriteLine("\n1. Új időszak hozzáadása");
			Console.WriteLine("2. Egy időszak törlése");
			Console.WriteLine("3. Összes időszak törlése");
			Console.WriteLine("0. Vissza");
			Console.Write("\nVálassz menüpontot: ");

			string? choice = Console.ReadLine();
			try
			{
				if (choice == "1")
				{
					Console.Write("Nap (pl. hétfő): ");
					string day = VolunteerDisplay.ReadText();
					Console.Write("Kezdet (ÓÓ:PP, pl. 08:00): ");
					string from = VolunteerDisplay.ReadText();
					Console.Write("Vég (ÓÓ:PP, pl. 12:00): ");
					string to = VolunteerDisplay.ReadText();

					_service.AddAvailability(_volunteer.Id, day, from, to);
					VolunteerDisplay.ShowSuccess("Új időszak hozzáadva.");
				}
				else if (choice == "2")
				{
					if (_volunteer.Availabilities.Count == 0)
					{
						throw new InvalidOperationException("Nincs törölhető időszak!");
					}

					for (int i = 0; i < _volunteer.Availabilities.Count; i++)
					{
						Availability a = _volunteer.Availabilities[i];
						Console.WriteLine($"{i + 1}. {a.Day} {a.From}-{a.To}");
					}

					Console.Write("\nMelyik időszakot töröljük (sorszám)? ");
					if (!int.TryParse(Console.ReadLine(), out int number))
					{
						throw new ArgumentException("A sorszámot számként kell megadni!");
					}

					_service.RemoveAvailability(_volunteer.Id, number);
					VolunteerDisplay.ShowSuccess("Az időszak törölve.");
				}
				else if (choice == "3")
				{
					_service.ClearAvailability(_volunteer.Id);
					VolunteerDisplay.ShowSuccess("Az elérhetőségeid törölve lettek.");
				}
			}
			catch (Exception ex)
			{
				VolunteerDisplay.ShowError($"Hiba: {ex.Message}");
			}
		}

		private void EditSkills()
		{
			Console.Clear();
			Console.WriteLine("--- VÁLLALT FELADATTÍPUSOK ---");
			Console.WriteLine($"Jelenleg vállalt típusok: {string.Join(", ", _volunteer.Skills)}\n");

			for (int i = 0; i < VolunteerService.TaskTypes.Length; i++)
			{
				Console.WriteLine($"{i + 1}. {VolunteerService.TaskTypes[i]}");
			}

			Console.Write("\nAdd meg a vállalt típusok számát vesszővel elválasztva (pl. 1,3), vagy 0 a visszalépéshez: ");
			string input = VolunteerDisplay.ReadText();
			if (input.Trim() == "0")
			{
				return;
			}

			List<string> skills = new List<string>();
			foreach (string part in input.Split(','))
			{
				if (int.TryParse(part.Trim(), out int index) && index >= 1 && index <= VolunteerService.TaskTypes.Length)
				{
					skills.Add(VolunteerService.TaskTypes[index - 1]);
				}
			}

			try
			{
				_service.SetSkills(_volunteer.Id, skills);
				VolunteerDisplay.ShowSuccess("A vállalt feladattípusok frissítve.");
			}
			catch (Exception ex)
			{
				VolunteerDisplay.ShowError($"Hiba: {ex.Message}");
			}
		}

		private void ShowHistory()
		{
			Console.Clear();
			Console.WriteLine("--- KORÁBBI FELADATAIM ---");
			List<VolunteerHistoryItem> history = _service.GetVolunteerHistory(_volunteer.Id);

			if (history.Count == 0)
			{
				Console.WriteLine("Még nincs lezárt feladatod.");
			}
			else
			{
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
			}

			VolunteerDisplay.Pause();
		}
	}
}
