using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ShelterManagement.App.Models
{
    public class Volunteer
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
		public string Email { get; set; } = string.Empty;
		public string Phone { get; set; } = string.Empty;
		public List<Availability> Availabilities { get; set; } = new();
        public List<string> Skills { get; set; } = new();
    }
}
