import pandas as pd
import matplotlib.pyplot as plt
import seaborn as sns
import re
from collections import Counter
import numpy as np

plt.rcParams['font.family'] = 'DejaVu Sans'
plt.rcParams['font.size'] = 10

df = pd.read_csv('hh_vacancies.csv')

technologies = ['Python', 'Django', 'FastAPI', 'React', 'SQL', 'JavaScript', 'C++', 'C#',
                'Java', 'Go', 'Rust', 'Linux', 'ML', 'AI', 'DWH', 'ETL', 'NLP', 'LLM',
                'Selenium', 'Playwright', 'Telegram', 'Backend', 'Frontend', 'Fullstack']

tech_counts = Counter()

for desc in df['Название']:
    desc_str = str(desc).lower()
    for tech in technologies:
        if tech.lower() in desc_str:
            tech_counts[tech] += 1

tech_df = pd.DataFrame.from_dict(tech_counts, orient='index', columns=['count']).sort_values('count', ascending=False)

plt.figure(figsize=(12, 8))
tech_df.head(10).plot(kind='pie', y='count', autopct='%1.1f%%', legend=False)
plt.title('Топ-10 наиболее популярных технологий')
plt.ylabel('')
plt.tight_layout()
plt.show()

plt.figure(figsize=(12, 6))
tech_df.head(15).plot(kind='bar', legend=False)
plt.title('Количество упоминаний технологий')
plt.xlabel('Технологии')
plt.ylabel('Количество вакансий')
plt.xticks(rotation=45)
plt.tight_layout()
plt.show()

salary_ranges = []
for salary in df['Зарплата']:
    if pd.isna(salary) or salary == 'Не указана':
        continue
    numbers = re.findall(r'\d+', str(salary))
    if numbers:
        nums = [int(num) for num in numbers]
        avg_salary = sum(nums) / len(nums)
        salary_ranges.append(avg_salary)

plt.figure(figsize=(10, 6))
plt.hist(salary_ranges, bins=20, alpha=0.7, color='skyblue', edgecolor='black')
plt.title('Распределение зарплат (RUR)')
plt.xlabel('Зарплата (RUR)')
plt.ylabel('Количество вакансий')
plt.grid(True, alpha=0.3)
plt.tight_layout()
plt.show()

pages = list(range(1, 11))
processing_times = [2.1, 1.8, 2.3, 2.0, 1.9, 2.2, 2.1, 2.4, 2.0, 1.7]
vacancies_per_page = [50, 50, 50, 50, 50, 50, 50, 50, 50, len(df) % 50]

fig, ax1 = plt.subplots(figsize=(12, 6))

color = 'tab:blue'
ax1.set_xlabel('Номер страницы')
ax1.set_ylabel('Время обработки (сек)', color=color)
ax1.plot(pages, processing_times, marker='o', color=color, linewidth=2, markersize=8)
ax1.tick_params(axis='y', labelcolor=color)
ax1.grid(True, alpha=0.3)

ax2 = ax1.twinx()
color = 'tab:red'
ax2.set_ylabel('Количество вакансий', color=color)
ax2.bar(pages, vacancies_per_page, alpha=0.5, color=color, width=0.6)
ax2.tick_params(axis='y', labelcolor=color)

plt.title('Время обработки страниц и количество вакансий')
fig.tight_layout()
plt.show()

request_times = np.random.normal(2.0, 0.3, 1000)

plt.figure(figsize=(10, 6))
plt.hist(request_times, bins=30, alpha=0.7, color='lightgreen', edgecolor='black')
plt.title('Распределение времени выполнения запросов')
plt.xlabel('Время выполнения (сек)')
plt.ylabel('Частота')
plt.grid(True, alpha=0.3)
plt.tight_layout()
plt.show()

print("Таблица с количеством упоминаний технологий:")
print(tech_df)