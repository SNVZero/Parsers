import urllib3
import time
import pandas as pd
import json
from bs4 import BeautifulSoup
from urllib.parse import urlencode

# Настройка HTTP-клиента
http = urllib3.PoolManager()

# Параметры парсинга
BASE_URL = "https://hh.ru/search/vacancy"
QUERY = "Python разработчик"
AREA = 1  # Москва
PAGINATION_LIMIT = 10

# Заголовки (имитируем реальный браузер)
headers = {
    "User-Agent": "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/128.0.0.0 Safari/537.36",
    "Accept": "text/html,application/xhtml+xml,application/xml;q=0.9,*/*;q=0.8",
    "Accept-Language": "ru-RU,ru;q=0.9",
}

def fetch_page(page_num):
    """Получить HTML-страницу."""
    params = {
        "text": QUERY,
        "area": AREA,
        "page": page_num,
        "hhtmFrom": "vacancy_search_list"
    }
    url = f"{BASE_URL}?{urlencode(params)}"
    try:
        response = http.request("GET", url, headers=headers)
        if response.status == 200:
            return response.data
        else:
            print(f"Ошибка {response.status} на странице {page_num}")
            return None
    except Exception as e:
        print(f"Исключение при запросе: {e}")
        return None

def parse_vacancies_from_json(html):
    """Извлечь вакансии из JSON в теге <template id='HH-Lux-InitialState'>."""
    soup = BeautifulSoup(html, "html.parser")
    template = soup.find("template", {"id": "HH-Lux-InitialState"})

    if not template:
        print("Тег <template id='HH-Lux-InitialState'> не найден.")
        return []

    try:
        # Извлекаем JSON из тега
        json_str = template.get_text()
        data = json.loads(json_str)

        # Путь к спискам вакансий
        vacancies = data["vacancySearchResult"]["vacancies"]

        result = []
        for vac in vacancies:
            title = vac["name"]
            company = vac["company"]["name"] if vac["company"] else "Не указана"
            location = vac["area"]["name"] if vac["area"] else "Не указана"

            # Обработка зарплаты (с учётом отсутствующих полей)
            comp = vac.get("compensation", {})
            if comp:
                salary_from = comp.get("from")
                salary_to = comp.get("to")
                currency = comp.get("currencyCode", "")

                if salary_from and salary_to:
                    salary = f"{salary_from}–{salary_to} {currency}"
                elif salary_from:
                    salary = f"от {salary_from} {currency}"
                elif salary_to:
                    salary = f"до {salary_to} {currency}"
                else:
                    salary = "Не указана"
            else:
                salary = "Не указана"

            link = f"https://hh.ru/vacancy/{vac['vacancyId']}"

            result.append({
                "Название": title,
                "Компания": company,
                "Локация": location,
                "Зарплата": salary,
                "Ссылка": link
            })
        return result
    except (KeyError, json.JSONDecodeError, TypeError) as e:
        print(f"Ошибка при парсинге JSON: {e}")
        return []

def main():
    all_vacancies = []
    for page in range(PAGINATION_LIMIT):
        print(f"Парсинг страницы {page + 1}...")
        html = fetch_page(page)
        if html:
            vacancies = parse_vacancies_from_json(html)
            print(f"На странице {page + 1} найдено {len(vacancies)} вакансий")
            all_vacancies.extend(vacancies)
        else:
            print(f"Не удалось загрузить страницу {page + 1}")
        time.sleep(2)  # Задержка между запросами

    # Сохранение в CSV
    if all_vacancies:
        df = pd.DataFrame(all_vacancies)
        df.to_csv("hh_vacancies.csv", index=False, encoding="utf-8")
        print(f"Сохранено {len(all_vacancies)} вакансий в hh_vacancies.csv")
    else:
        print("Не удалось извлечь ни одной вакансии. Проверьте:")
        print("1. Доступность сайта hh.ru")
        print("2. Актуальность селектора тега <template id='HH-Lux-InitialState'>")
        print("3. Структура JSON в теге (может измениться)")

if __name__ == "__main__":
    main()
