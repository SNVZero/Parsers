using System;
using System.Collections.Generic;

namespace HHruParser.Models
{
	public class Vacancy
	{
		public string? Title { get; set; }
		public string? Company { get; set; }
		public string? Salary { get; set; }
		public string? Location { get; set; }
		public string? Experience { get; set; }
		public string? EmploymentType { get; set; }
		public string? Description { get; set; }
		public string? Skills { get; set; }
		public string? Url { get; set; }
		public DateTime? PublishedDate { get; set; }
	}

	public class SearchParameters
	{
		public List<string> Keywords { get; set; } = new List<string>();
		public string Area { get; set; } = "1";
		public int Page { get; set; } = 0;
		public int ItemsPerPage { get; set; } = 20;
	}
}