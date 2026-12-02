using System;

namespace ShelterManagement.App.Models
{
	public class VolunteerApplication
	{
		public int Id { get; set; }
		public int VolunteerId { get; set; }
		public int TaskId { get; set; }
		public DateTime ApplicationDate { get; set; }
		public string Status { get; set; } = string.Empty;
	}
}
