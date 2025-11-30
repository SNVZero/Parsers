using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using HHruParser.Models;
using Newtonsoft.Json;

namespace HHruParser.Services
{
	public class VacancyParserService
	{
		private readonly HHruParser _parser;

		public VacancyParserService()
		{
			_parser = new HHruParser();
		}

		public async Task ParseAndSaveVacancies(List<string> technologies)
		{
			Console.WriteLine("🎯 Настройка параметров поиска...");

			var parameters = new SearchParameters
			{
				Keywords = technologies,
				Area = "1", // Москва
				Page = 0
			};

			Console.WriteLine("🚀 Запуск парсера HH.ru...");
			Console.WriteLine($"🔍 Поиск по: {string.Join(", ", technologies)}");
			Console.WriteLine("📍 Регион: Москва");
			Console.WriteLine("⏳ Пожалуйста, подождите...\n");

			var startTime = DateTime.Now;
			var vacancies = await _parser.ParseVacanciesAsync(parameters);
			var endTime = DateTime.Now;

			Console.WriteLine($"\n⏱️ Время выполнения: {(endTime - startTime).TotalSeconds:F1} секунд");
			Console.WriteLine($"📊 Всего найдено вакансий: {vacancies.Count}");

			if (vacancies.Count > 0)
			{
				// Сохраняем в JSON
				var json = JsonConvert.SerializeObject(vacancies, Formatting.Indented);
				var fileName = $"vacancies_{DateTime.Now:yyyyMMddHHmmss}.json";
				System.IO.File.WriteAllText(fileName, json);

				Console.WriteLine($"💾 Данные сохранены в: {fileName}");

				// Выводим краткую статистику
				PrintStatistics(vacancies);

				// Выводим результаты
				PrintResults(vacancies);
			}
			else
			{
				Console.WriteLine("\n❌ Вакансии не найдены. Возможные причины:");
				Console.WriteLine("   • Сайт hh.ru изменил структуру");
				Console.WriteLine("   • Запросы блокируются анти-бот системой");
				Console.WriteLine("   • Нет вакансий по указанным технологиям");
				Console.WriteLine("   • Проблемы с сетью или доступом");
			}
		}

		private void PrintStatistics(List<Vacancy> vacancies)
		{
			Console.WriteLine("\n📈 СТАТИСТИКА:");
			Console.WriteLine($"   • Всего вакансий: {vacancies.Count}");

			var withSalary = vacancies.Count(v => !v.Salary?.Contains("Не указана") ?? false);
			Console.WriteLine($"   • С указанной зарплатой: {withSalary}");

			var companies = vacancies.Select(v => v.Company).Distinct().Count();
			Console.WriteLine($"   • Уникальных компаний: {companies}");
		}

		private void PrintResults(List<Vacancy> vacancies)
		{
			Console.WriteLine("\n" + new string('=', 100));
			Console.WriteLine("🎯 РЕЗУЛЬТАТЫ ПАРСИНГА");
			Console.WriteLine(new string('=', 100));

			for (int i = 0; i < Math.Min(vacancies.Count, 15); i++) // Покажем первые 15
			{
				var vacancy = vacancies[i];
				Console.WriteLine($"\n#{i + 1} 📌 {vacancy.Title}");
				Console.WriteLine($"   🏢 Компания: {vacancy.Company}");
				Console.WriteLine($"   💰 Зарплата: {vacancy.Salary}");
				Console.WriteLine($"   📍 Локация: {vacancy.Location}");

				if (!string.IsNullOrEmpty(vacancy.Url))
				{
					Console.WriteLine($"   🔗 Ссылка: {vacancy.Url}");
				}

				if (i < vacancies.Count - 1) // Не печатаем разделитель после последней вакансии
				{
					Console.WriteLine(new string('-', 100));
				}
			}

			if (vacancies.Count > 15)
			{
				Console.WriteLine($"\n... и еще {vacancies.Count - 15} вакансий");
			}
		}
	}
}