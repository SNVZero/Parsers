using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Threading.Tasks;
using HtmlAgilityPack;
using HHruParser.Models;

namespace HHruParser.Services
{
	public class HHruParser
	{
		private readonly HttpClient _httpClient;
		private const string BaseUrl = "https://hh.ru";

		public HHruParser()
		{
			var handler = new HttpClientHandler()
			{
				AutomaticDecompression = System.Net.DecompressionMethods.GZip | System.Net.DecompressionMethods.Deflate
			};

			_httpClient = new HttpClient(handler);
			_httpClient.DefaultRequestHeaders.Add("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36");
			_httpClient.DefaultRequestHeaders.Add("Accept", "text/html,application/xhtml+xml,application/xml;q=0.9,image/avif,image/webp,image/apng,*/*;q=0.8");
			_httpClient.DefaultRequestHeaders.Add("Accept-Language", "ru-RU,ru;q=0.9,en-US;q=0.8,en;q=0.7");
			_httpClient.DefaultRequestHeaders.Add("Accept-Encoding", "gzip, deflate, br");
			_httpClient.Timeout = TimeSpan.FromSeconds(30);
		}

		public async Task<List<Vacancy>> ParseVacanciesAsync(SearchParameters parameters)
		{
			var vacancies = new List<Vacancy>();

			try
			{
				Console.WriteLine("📄 Загрузка страницы с вакансиями...");
				var pageVacancies = await ParsePageAsync(parameters, 0);

				if (pageVacancies != null && pageVacancies.Any())
				{
					vacancies.AddRange(pageVacancies);
					Console.WriteLine($"✅ Успешно получено: {pageVacancies.Count} вакансий");
				}
			}
			catch (Exception ex)
			{
				Console.WriteLine($"🔥 Ошибка: {ex.Message}");
			}

			return vacancies;
		}

		private async Task<List<Vacancy>> ParsePageAsync(SearchParameters parameters, int page)
		{
			var vacancies = new List<Vacancy>();

			var searchUrl = BuildSearchUrl(parameters, page);
			Console.WriteLine($"🔗 URL: {searchUrl}");

			try
			{
				// Добавляем задержку перед запросом
				await Task.Delay(1000);

				var response = await _httpClient.GetAsync(searchUrl);
				if (!response.IsSuccessStatusCode)
				{
					Console.WriteLine($"❌ HTTP ошибка: {response.StatusCode}");
					return vacancies;
				}

				var htmlContent = await response.Content.ReadAsStringAsync();
				var htmlDocument = new HtmlDocument();
				htmlDocument.LoadHtml(htmlContent);

				Console.WriteLine($"📊 Загружено: {htmlContent.Length} символов");

				// Сохраняем HTML для отладки
				await File.WriteAllTextAsync("debug_page.html", htmlContent);
				Console.WriteLine("💾 HTML сохранен в debug_page.html");

				// Ищем ВСЕ возможные блоки вакансий
				var vacancyNodes = FindVacancyNodes(htmlDocument);
				Console.WriteLine($"🔍 Найдено блоков вакансий: {vacancyNodes.Count}");

				if (!vacancyNodes.Any())
				{
					AnalyzePageStructure(htmlDocument);
					return vacancies;
				}

				// Анализируем первый блок для отладки
				if (vacancyNodes.Any())
				{
					Console.WriteLine("\n Анализ первого блока вакансии:");
					AnalyzeFirstVacancyBlock(vacancyNodes.First());
				}

				// Парсим каждую вакансию
				int successCount = 0;
				foreach (var vacancyNode in vacancyNodes.Take(5))
				{
					try
					{
						var vacancy = ParseVacancyItem(vacancyNode);
						if (vacancy != null && !string.IsNullOrEmpty(vacancy.Title))
						{
							vacancies.Add(vacancy);
							successCount++;
							Console.WriteLine($" '{vacancy.Title}'");
						}
					}
					catch (Exception ex)
					{
						Console.WriteLine($" Ошибка вакансии: {ex.Message}");
					}
				}

				Console.WriteLine($" Успешно распарсено: {successCount}/{vacancyNodes.Count}");

			}
			catch (Exception ex)
			{
				Console.WriteLine($" Ошибка загрузки: {ex.Message}");
			}

			return vacancies;
		}

		private List<HtmlNode> FindVacancyNodes(HtmlDocument htmlDocument)
		{
			var nodes = new List<HtmlNode>();

			// Все возможные селекторы для блоков вакансий
			var xpaths = new[]
			{
					 "//div[contains(@class, 'vacancy-serp-item')]",
					 "//div[contains(@data-qa, 'vacancy-serp__vacancy')]",
					 "//div[contains(@class, 'serp-item')]",
					 "//div[@class='vacancy-serp-item']",
					 "//div[contains(@class, 'vacancy-card')]",
					 "//article[contains(@class, 'vacancy')]",
					 "//div[contains(@class, 'vacancy')]",
					 "//*[contains(@class, 'vacancy-serp-item')]",
					 "//*[contains(@data-qa, 'vacancy-serp__vacancy')]"
				};

			foreach (var xpath in xpaths)
			{
				try
				{
					var foundNodes = htmlDocument.DocumentNode.SelectNodes(xpath);
					if (foundNodes != null && foundNodes.Any())
					{
						Console.WriteLine($"✅ XPath '{xpath}' нашел {foundNodes.Count} элементов");
						nodes.AddRange(foundNodes);
					}
				}
				catch (Exception ex)
				{
					Console.WriteLine($" Ошибка XPath '{xpath}': {ex.Message}");
				}
			}

			return nodes.Distinct().ToList();
		}

		private void AnalyzePageStructure(HtmlDocument htmlDocument)
		{
			Console.WriteLine("\n Анализ структуры страницы:");

			// Ищем все элементы с классами содержащими vacancy
			var vacancyElements = htmlDocument.DocumentNode.Descendants()
				 .Where(n => n.NodeType == HtmlNodeType.Element)
				 .Where(n =>
					  (!string.IsNullOrEmpty(n.GetAttributeValue("class", "")) &&
						(n.GetAttributeValue("class", "").Contains("vacancy") ||
						 n.GetAttributeValue("class", "").Contains("serp-item"))) ||
					  (!string.IsNullOrEmpty(n.GetAttributeValue("data-qa", "")) &&
						n.GetAttributeValue("data-qa", "").Contains("vacancy")))
				 .Take(20)
				 .ToList();

			Console.WriteLine($"Найдено элементов с vacancy/serp: {vacancyElements.Count}");

			foreach (var element in vacancyElements)
			{
				var classes = element.GetAttributeValue("class", "");
				var dataQa = element.GetAttributeValue("data-qa", "");
				var id = element.GetAttributeValue("id", "");

				Console.WriteLine($"Элемент: class='{classes}' data-qa='{dataQa}' id='{id}'");

				// Покажем внутреннюю структуру первого элемента
				if (element == vacancyElements.First())
				{
					Console.WriteLine("Внутренняя структура первого элемента:");
					var children = element.ChildNodes.Take(10);
					foreach (var child in children)
					{
						if (child.NodeType == HtmlNodeType.Element)
						{
							Console.WriteLine($"   → {child.Name}: class='{child.GetAttributeValue("class", "")}' data-qa='{child.GetAttributeValue("data-qa", "")}'");
						}
					}
				}
			}
		}

		private void AnalyzeFirstVacancyBlock(HtmlNode vacancyNode)
		{
			Console.WriteLine("🔍 Анализ структуры блока вакансии:");

			// Ищем заголовок
			var titleNodes = vacancyNode.Descendants()
				 .Where(n => n.Name == "a" &&
								(n.GetAttributeValue("class", "").Contains("title") ||
								 n.GetAttributeValue("data-qa", "").Contains("title") ||
								 n.GetAttributeValue("href", "").Contains("/vacancy/")))
				 .ToList();

			Console.WriteLine($"Найдено ссылок-заголовков: {titleNodes.Count}");
			foreach (var node in titleNodes)
			{
				Console.WriteLine($"   Ссылка: class='{node.GetAttributeValue("class", "")}' data-qa='{node.GetAttributeValue("data-qa", "")}' href='{node.GetAttributeValue("href", "")}'");
				Console.WriteLine($"   Текст: {WebUtility.HtmlDecode(node.InnerText)?.Trim()}");
			}

			// Ищем компанию
			var companyNodes = vacancyNode.Descendants()
				 .Where(n => n.GetAttributeValue("class", "").Contains("company") ||
								n.GetAttributeValue("data-qa", "").Contains("employer"))
				 .ToList();

			Console.WriteLine($"Найдено элементов компании: {companyNodes.Count}");
			foreach (var node in companyNodes)
			{
				Console.WriteLine($"   Компания: class='{node.GetAttributeValue("class", "")}' data-qa='{node.GetAttributeValue("data-qa", "")}'");
				Console.WriteLine($"   Текст: {WebUtility.HtmlDecode(node.InnerText)?.Trim()}");
			}
		}

		private Vacancy? ParseVacancyItem(HtmlNode node)
		{
			var vacancy = new Vacancy();

			try
			{
				// 1. Заголовок - ищем все возможные варианты
				var titleNode = FindTitleNode(node);
				if (titleNode != null)
				{
					vacancy.Title = WebUtility.HtmlDecode(titleNode.InnerText)?.Trim();
					var href = titleNode.GetAttributeValue("href", "");

					if (!string.IsNullOrEmpty(href))
					{
						vacancy.Url = href.StartsWith("http") ? href : BaseUrl + href;
					}
				}

				// 2. Компания
				vacancy.Company = FindCompany(node);

				// 3. Зарплата
				vacancy.Salary = FindSalary(node);

				// 4. Локация
				vacancy.Location = FindLocation(node);

				// Проверяем, что есть хотя бы заголовок
				if (string.IsNullOrEmpty(vacancy.Title))
				{
					Console.WriteLine(" Пропускаем вакансию без заголовка");
					return null;
				}

				// Заполняем значения по умолчанию
				vacancy.Company ??= "Не указана";
				vacancy.Salary ??= "Не указана";
				vacancy.Location ??= "Не указано";

			}
			catch (Exception ex)
			{
				Console.WriteLine($"⚠️ Ошибка парсинга элемента: {ex.Message}");
				return null;
			}

			return vacancy;
		}

		private HtmlNode? FindTitleNode(HtmlNode node)
		{
			var selectors = new[]
			{
					 ".//a[contains(@class, 'serp-item__title')]",
					 ".//a[contains(@data-qa, 'serp-item__title')]",
					 ".//a[contains(@data-qa, 'vacancy-serp__vacancy-title')]",
					 ".//a[contains(@class, 'vacancy-serp-item__title')]",
					 ".//a[contains(@href, '/vacancy/')]",
					 ".//a[contains(@class, 'bloko-link')]"
				};

			foreach (var selector in selectors)
			{
				var foundNode = node.SelectSingleNode(selector);
				if (foundNode != null) return foundNode;
			}

			return null;
		}

		private string? FindCompany(HtmlNode node)
		{
			var selectors = new[]
			{
					 ".//a[contains(@data-qa, 'vacancy-serp__vacancy-employer')]",
					 ".//div[contains(@class, 'vacancy-serp-item__meta-info-company')]",
					 ".//div[contains(@class, 'bloko-text')]",
					 ".//span[contains(@class, 'company')]"
				};

			foreach (var selector in selectors)
			{
				var foundNode = node.SelectSingleNode(selector);
				if (foundNode != null)
					return WebUtility.HtmlDecode(foundNode.InnerText)?.Trim();
			}

			return null;
		}

		private string? FindSalary(HtmlNode node)
		{
			var selectors = new[]
			{
					 ".//span[contains(@data-qa, 'vacancy-serp__vacancy-compensation')]",
					 ".//div[contains(@class, 'vacancy-serp-item__compensation')]",
					 ".//span[contains(@class, 'compensation')]"
				};

			foreach (var selector in selectors)
			{
				var foundNode = node.SelectSingleNode(selector);
				if (foundNode != null)
					return WebUtility.HtmlDecode(foundNode.InnerText)?.Trim();
			}

			return null;
		}

		private string? FindLocation(HtmlNode node)
		{
			var selectors = new[]
			{
					 ".//div[contains(@data-qa, 'vacancy-serp__vacancy-address')]",
					 ".//span[contains(@data-qa, 'vacancy-serp__vacancy-address')]",
					 ".//div[contains(@class, 'vacancy-serp-item__meta-info')]"
				};

			foreach (var selector in selectors)
			{
				var foundNode = node.SelectSingleNode(selector);
				if (foundNode != null)
					return WebUtility.HtmlDecode(foundNode.InnerText)?.Trim();
			}

			return null;
		}

		private string BuildSearchUrl(SearchParameters parameters, int page)
		{
			var keywords = string.Join("+", parameters.Keywords.Select(k =>
				 Uri.EscapeDataString(k)));

			return $"{BaseUrl}/search/vacancy?text={keywords}&area={parameters.Area}&page={page}";
		}
	}
}