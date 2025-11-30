using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Net.Http;
using System.Threading.Tasks;
using System.Diagnostics;
using HtmlAgilityPack;
using CsvHelper;

namespace HhRuScraper
{
	class Program
	{
		// HTTP‑клиент для загрузки страниц
		static readonly HttpClient client = new HttpClient();

		static async Task Main(string[] args)
		{
			// URLs страниц поиска на hh.ru (пример: Python‑разработчики в Москве)
			var searchUrls = new List<string>
				{
					 "https://hh.ru/search/vacancy?text=Python&area=1&page=0",
					 "https://hh.ru/search/vacancy?text=Python&area=1&page=1",
					 "https://hh.ru/search/vacancy?text=Python&area=1&page=2"
                // Добавьте больше страниц при необходимости
            };

			var pageAnalysis = new List<PageData>();
			var allTechnologies = new List<string>();

			foreach (var url in searchUrls)
			{
				try
				{
					Console.WriteLine($"Загружаю: {url}");

					// Этичная задержка между запросами (2 секунды)
					await Task.Delay(2000);

					// Замер времени загрузки
					var stopwatch = Stopwatch.StartNew();
					var response = await client.GetAsync(url);
					stopwatch.Stop();

					if (!response.IsSuccessStatusCode)
					{
						Console.WriteLine($"Ошибка HTTP: {response.StatusCode} для {url}");
						continue;
					}

					string html = await response.Content.ReadAsStringAsync();
					var htmlDoc = new HtmlDocument();
					htmlDoc.LoadHtml(html);

					double loadTime = Math.Round(stopwatch.Elapsed.TotalSeconds, 2);

					int pageNum = ExtractPageNumber(url);

					// Селектор для блоков вакансий на hh.ru
					// ...

					var jobNodes = htmlDoc.DocumentNode.SelectNodes("//div[contains(@class, 'vacancy-serp-item')]");
					int jobCount = jobNodes?.Count ?? 0;

					pageAnalysis.Add(new PageData
					{
						Page = pageNum,
						LoadTimeSec = loadTime,
						JobCount = jobCount
					});

					// Извлекаем названия вакансий и ищем технологии
					if (jobNodes != null)  // Проверяем на null
					{
						foreach (var jobNode in jobNodes)
						{
							var titleNode = jobNode.SelectSingleNode(".//a[contains(@class, 'serp-item__title')]");
							if (titleNode != null)
							{
								string title = titleNode.InnerText.Trim();
								var techs = ExtractTechnologies(title);
								allTechnologies.AddRange(techs);
							}
						}
					}

					// ...

				}
				catch (Exception ex)
				{
					Console.WriteLine($"Ошибка при загрузке {url}: {ex.Message}");
				}
			}

			// Анализируем частоты технологий
			var techCounter = allTechnologies
				 .GroupBy(t => t)
				 .Select(g => new TechData
				 {
					 Technology = g.Key,
					 Mentions = g.Count()
				 })
				 .OrderByDescending(t => t.Mentions)
				 .ToList();

			// Выводим результаты в консоль
			Console.WriteLine("\n=== АНАЛИЗ ТЕХНОЛОГИЙ ===");
			foreach (var tech in techCounter)
			{
				Console.WriteLine($"{tech.Technology}: {tech.Mentions} упоминаний");
			}

			Console.WriteLine("\n=== ЗАГРУЗКА СТРАНИЦ ===");
			foreach (var page in pageAnalysis)
			{
				Console.WriteLine($"Страница {page.Page}: {page.JobCount} вакансий, {page.LoadTimeSec} сек");
			}

			// Сохраняем в CSV
			SaveToCsv(pageAnalysis, "page_analysis.csv");
			SaveToCsv(techCounter, "technologies.csv");

			Console.WriteLine("\nДанные сохранены в page_analysis.csv и technologies.csv");
		}

		/// <summary>
		/// Извлекает номер страницы из URL (page=0, page=1 и т.д.)
		/// </summary>
		static int ExtractPageNumber(string url)
		{
			var match = System.Text.RegularExpressions.Regex.Match(url, @"page=(\d+)");
			return match.Success ? int.Parse(match.Groups[1].Value) : 0;
		}

		/// <summary>
		/// Ищет упоминания технологий в тексте
		/// </summary>
		static List<string> ExtractTechnologies(string text)
		{
			var technologies = new List<string> {
					 "Python", "Java", "JavaScript", "C++", "Go", "Rust",
					 "SQL", "PostgreSQL", "MySQL", "MongoDB",
					 "Docker", "Kubernetes", "AWS", "Azure", "GCP",
					 "Git", "Linux", "React", "Angular", "Vue.js",
					 "ML", "AI", "TensorFlow", "PyTorch", "Spark"
				};

			var found = new List<string>();
			foreach (var tech in technologies)
			{
				if (text.IndexOf(tech, StringComparison.OrdinalIgnoreCase) >= 0)
				{
					found.Add(tech);
				}
			}
			return found;
		}

		/// <summary>
		/// Сохраняет список объектов в CSV‑файл
		/// </summary>
		static void SaveToCsv<T>(List<T> data, string fileName)
		{
			using (var writer = new StreamWriter(fileName))
			using (var csv = new CsvWriter(writer, System.Globalization.CultureInfo.InvariantCulture))
			{
				csv.WriteRecords(data);
			}
		}
	}

	/// <summary>
	/// Данные о загрузке страницы
	/// </summary>
	class PageData
	{
		public int Page { get; set; }
		public double LoadTimeSec { get; set; }
		public int JobCount { get; set; }
	}

	/// <summary>
	/// Данные об упоминаниях технологии
	/// </summary>
	class TechData
	{
		public string? Technology { get; set; }  // nullable (может быть null)
		public int Mentions { get; set; }
	}
}
