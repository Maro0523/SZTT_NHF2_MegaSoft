using System;
using System.Collections.Generic;
using ShelterManagement.App.Models;

namespace ShelterManagement.App.UI
{
	// Kozos kiiratas az onkentes modul menuihez
	public static class VolunteerDisplay
	{
		public static string DescribeTask(VolunteerTask task, ShelterData data)
		{
			string animalText = "nincs";
			if (task.AnimalId.HasValue)
			{
				foreach (var a in data.Animals)
				{
					if (a.Id == task.AnimalId.Value)
					{
						animalText = $"{a.Name} (#{a.Id})";
					}
				}
			}

			string status = "";
			if (task.Completed)
			{
				status = "lezárt";
			}
			else
			{
				status = "nyitott";
			}
			return $"[{task.Id}] {task.Type} | {task.StartTime:yyyy-MM-dd HH:mm} | {task.DurationMinutes} perc | állat: {animalText} | " +
				$"önkéntesek: {task.AssignedVolunteerIds.Count}/{task.RequiredVolunteers} | {status}";
		}

		public static string DescribeAvailabilities(Volunteer volunteer)
		{
			if (volunteer.Availabilities.Count == 0)
			{
				return "nincs megadva";
			}

			List<string> parts = new List<string>();
			foreach (var a in volunteer.Availabilities)
			{
				parts.Add($"{a.Day} {a.From}-{a.To}");
			}
			return string.Join(", ", parts);
		}

		public static void ShowError(string msg)
		{
			Console.ForegroundColor = ConsoleColor.Red;
			Console.WriteLine($"\n{msg}");
			Console.ResetColor();
			Pause();
		}

		public static void ShowSuccess(string msg)
		{
			Console.ForegroundColor = ConsoleColor.Green;
			Console.WriteLine($"\n{msg}");
			Console.ResetColor();
			Pause();
		}

		public static void Pause()
		{
			Console.WriteLine("\nEnter a folytatáshoz...");
			Console.ReadLine();
		}

		public static string ReadText()
		{
			string? line = Console.ReadLine();
			if (line == null)
			{
				return "";
			}
			return line;
		}
	}
}
