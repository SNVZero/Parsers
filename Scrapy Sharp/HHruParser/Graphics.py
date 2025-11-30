import pandas as pd
import matplotlib.pyplot as plt
import seaborn as sns
import numpy as np
from matplotlib import rcParams
import warnings
warnings.filterwarnings('ignore')

# Настройка стиля для красивых графиков
plt.style.use('seaborn-v0_8')
rcParams['font.family'] = 'DejaVu Sans'
rcParams['figure.figsize'] = (12, 8)

class VacancyAnalyzer:
    def __init__(self, tech_file='hh_vacancies_tech.csv', market_file='hh_vacancies_market.csv'):
        self.tech_df = pd.read_csv(tech_file)
        self.market_df = pd.read_csv(market_file)
        
        # Обработка зарплат
        self.tech_df = self._process_salaries(self.tech_df)
        self.market_df = self._process_salaries(self.market_df)
        
        # Добавляем категории
        self.tech_df['Категория'] = 'IT'
        self.market_df['Категория'] = 'Общий рынок'
        
        # Объединяем данные
        self.combined_df = pd.concat([self.tech_df, self.market_df], ignore_index=True)
    
    def _process_salaries(self, df):
        """Обработка столбца с зарплатами"""
        df = df.copy()
        
        # Извлекаем минимальную и максимальную зарплату
        df[['ЗП_мин', 'ЗП_макс']] = df['Зарплата'].apply(self._extract_salary).apply(pd.Series)
        
        # Вычисляем среднюю зарплату
        df['ЗП_средняя'] = (df['ЗП_мин'] + df['ЗП_макс']) / 2
        
        return df
    
    def _extract_salary(self, salary_str):
        """Извлечение числовых значений зарплаты из строки"""
        if pd.isna(salary_str) or salary_str == 'Не указана':
            return pd.Series([np.nan, np.nan])
        
        try:
            # Убираем валюту и лишние символы
            clean_str = salary_str.replace('RUB', '').replace(' ', '').replace('–', '-')
            
            if 'от' in clean_str:
                min_salary = int(clean_str.replace('от', ''))
                max_salary = min_salary * 1.5  # Оценочное значение
            elif 'до' in clean_str:
                max_salary = int(clean_str.replace('до', ''))
                min_salary = max_salary * 0.7  # Оценочное значение
            elif '-' in clean_str:
                parts = clean_str.split('-')
                min_salary = int(parts[0])
                max_salary = int(parts[1])
            else:
                return pd.Series([np.nan, np.nan])
                
            return pd.Series([min_salary, max_salary])
        except:
            return pd.Series([np.nan, np.nan])
    
    def plot_salary_comparison(self):
        """Сравнение зарплат по категориям"""
        fig, (ax1, ax2) = plt.subplots(1, 2, figsize=(16, 6))
        
        # Боксплот
        salary_data = [self.tech_df['ЗП_средняя'].dropna(), 
                      self.market_df['ЗП_средняя'].dropna()]
        
        ax1.boxplot(salary_data, labels=['IT вакансии', 'Общий рынок'])
        ax1.set_title('Распределение зарплат по категориям', fontsize=14, fontweight='bold')
        ax1.set_ylabel('Зарплата (руб)', fontsize=12)
        ax1.grid(True, alpha=0.3)
        
        # Столбчатая диаграмма средних зарплат
        categories = ['IT вакансии', 'Общий рынок']
        means = [self.tech_df['ЗП_средняя'].mean(), self.market_df['ЗП_средняя'].mean()]
        stds = [self.tech_df['ЗП_средняя'].std(), self.market_df['ЗП_средняя'].std()]
        
        bars = ax2.bar(categories, means, yerr=stds, capsize=10, 
                      color=['#ff6b6b', '#4ecdc4'], alpha=0.8)
        ax2.set_title('Средние зарплаты по категориям', fontsize=14, fontweight='bold')
        ax2.set_ylabel('Средняя зарплата (руб)', fontsize=12)
        
        # Добавляем значения на столбцы
        for bar, value in zip(bars, means):
            ax2.text(bar.get_x() + bar.get_width()/2, bar.get_height() + 5000,
                    f'{value:,.0f}'.replace(',', ' '), ha='center', va='bottom', fontweight='bold')
        
        plt.tight_layout()
        plt.savefig('salary_comparison.png', dpi=300, bbox_inches='tight')
        plt.show()
    
    def plot_company_analysis(self):
        """Анализ компаний в IT секторе"""
        fig, (ax1, ax2) = plt.subplots(1, 2, figsize=(16, 6))
        
        # Топ компаний по количеству вакансий
        company_counts = self.tech_df['Компания'].value_counts().head(10)
        
        ax1.barh(company_counts.index, company_counts.values, color='skyblue')
        ax1.set_title('Топ-10 компаний по количеству IT вакансий', fontsize=14, fontweight='bold')
        ax1.set_xlabel('Количество вакансий', fontsize=12)
        
        # Средние зарплаты по компаниям (топ-8)
        company_salaries = self.tech_df.groupby('Компания')['ЗП_средняя'].mean().sort_values(ascending=False).head(8)
        
        ax2.bar(company_salaries.index, company_salaries.values, color='lightcoral')
        ax2.set_title('Топ-8 компаний по средней зарплате (IT)', fontsize=14, fontweight='bold')
        ax2.set_ylabel('Средняя зарплата (руб)', fontsize=12)
        ax2.tick_params(axis='x', rotation=45)
        
        plt.tight_layout()
        plt.savefig('company_analysis.png', dpi=300, bbox_inches='tight')
        plt.show()
    
    def plot_salary_distribution(self):
        """Распределение зарплат"""
        fig, (ax1, ax2) = plt.subplots(1, 2, figsize=(16, 6))
        
        # Гистограмма IT зарплат
        ax1.hist(self.tech_df['ЗП_средняя'].dropna(), bins=15, alpha=0.7, color='#3498db', edgecolor='black')
        ax1.axvline(self.tech_df['ЗП_средняя'].mean(), color='red', linestyle='--', linewidth=2, 
                   label=f'Средняя: {self.tech_df["ЗП_средняя"].mean():.0f} руб')
        ax1.set_title('Распределение зарплат в IT секторе', fontsize=14, fontweight='bold')
        ax1.set_xlabel('Зарплата (руб)', fontsize=12)
        ax1.set_ylabel('Количество вакансий', fontsize=12)
        ax1.legend()
        ax1.grid(True, alpha=0.3)
        
        # Сравнительная гистограмма
        ax2.hist(self.tech_df['ЗП_средняя'].dropna(), bins=15, alpha=0.7, label='IT', color='#3498db')
        ax2.hist(self.market_df['ЗП_средняя'].dropna(), bins=15, alpha=0.7, label='Общий рынок', color='#e74c3c')
        ax2.set_title('Сравнение распределения зарплат', fontsize=14, fontweight='bold')
        ax2.set_xlabel('Зарплата (руб)', fontsize=12)
        ax2.set_ylabel('Количество вакансий', fontsize=12)
        ax2.legend()
        ax2.grid(True, alpha=0.3)
        
        plt.tight_layout()
        plt.savefig('salary_distribution.png', dpi=300, bbox_inches='tight')
        plt.show()
    
    def plot_technology_analysis(self):
        """Анализ по технологиям и специализациям"""
        # Создаем категории на основе названий вакансий
        def categorize_vacancy(title):
            title_lower = title.lower()
            if 'senior' in title_lower or 'lead' in title_lower:
                return 'Senior/Lead'
            elif 'middle' in title_lower:
                return 'Middle'
            elif 'junior' in title_lower:
                return 'Junior'
            elif 'data' in title_lower or 'analyst' in title_lower:
                return 'Data'
            elif 'devops' in title_lower:
                return 'DevOps'
            elif 'fullstack' in title_lower:
                return 'Fullstack'
            elif 'backend' in title_lower:
                return 'Backend'
            else:
                return 'Other'
        
        tech_categorized = self.tech_df.copy()
        tech_categorized['Уровень/Специализация'] = tech_categorized['Название'].apply(categorize_vacancy)
        
        fig, (ax1, ax2) = plt.subplots(1, 2, figsize=(16, 6))
        
        # Количество вакансий по специализациям
        specialization_counts = tech_categorized['Уровень/Специализация'].value_counts()
        
        ax1.pie(specialization_counts.values, labels=specialization_counts.index, autopct='%1.1f%%',
               startangle=90, colors=plt.cm.Pastel1(np.linspace(0, 1, len(specialization_counts))))
        ax1.set_title('Распределение IT вакансий по специализациям', fontsize=14, fontweight='bold')
        
        # Средние зарплаты по специализациям
        specialization_salaries = tech_categorized.groupby('Уровень/Специализация')['ЗП_средняя'].mean().sort_values(ascending=True)
        
        ax2.barh(specialization_salaries.index, specialization_salaries.values, color='lightgreen')
        ax2.set_title('Средние зарплаты по специализациям (IT)', fontsize=14, fontweight='bold')
        ax2.set_xlabel('Средняя зарплата (руб)', fontsize=12)
        
        # Добавляем значения на столбцы
        for i, value in enumerate(specialization_salaries.values):
            ax2.text(value + 5000, i, f'{value:,.0f}'.replace(',', ' '), 
                    va='center', fontweight='bold')
        
        plt.tight_layout()
        plt.savefig('technology_analysis.png', dpi=300, bbox_inches='tight')
        plt.show()
    
    def plot_market_comparison(self):
        """Сравнение IT рынка с общим рынком труда"""
        # Группируем по категориям для сравнения
        comparison_data = self.combined_df.groupby('Категория').agg({
            'ЗП_средняя': ['count', 'mean', 'std', 'min', 'max']
        }).round()
        
        # Переименовываем колонки для удобства
        comparison_data.columns = ['Количество', 'Средняя', 'Стд', 'Мин', 'Макс']
        
        fig, axes = plt.subplots(2, 2, figsize=(15, 10))
        axes = axes.flatten()
        
        # 1. Количество вакансий
        axes[0].bar(comparison_data.index, comparison_data['Количество'], 
                   color=['#3498db', '#e74c3c'], alpha=0.8)
        axes[0].set_title('Количество вакансий по категориям', fontsize=12, fontweight='bold')
        axes[0].set_ylabel('Количество', fontsize=10)
        
        # 2. Средние зарплаты
        axes[1].bar(comparison_data.index, comparison_data['Средняя'], 
                   color=['#3498db', '#e74c3c'], alpha=0.8)
        axes[1].set_title('Средние зарплаты по категориям', fontsize=12, fontweight='bold')
        axes[1].set_ylabel('Зарплата (руб)', fontsize=10)
        
        # 3. Диапазон зарплат
        for i, category in enumerate(comparison_data.index):
            axes[2].errorbar(i, comparison_data.loc[category, 'Средняя'], 
                           yerr=comparison_data.loc[category, 'Стд'],
                           fmt='o', markersize=10, capsize=10, 
                           label=category, color=['#3498db', '#e74c3c'][i])
        axes[2].set_title('Зарплаты со стандартным отклонением', fontsize=12, fontweight='bold')
        axes[2].set_ylabel('Зарплата (руб)', fontsize=10)
        axes[2].set_xticks(range(len(comparison_data)))
        axes[2].set_xticklabels(comparison_data.index)
        axes[2].legend()
        
        # 4. Соотношение мин/макс зарплат
        categories = comparison_data.index
        min_salaries = comparison_data['Мин']
        max_salaries = comparison_data['Макс']
        
        x = np.arange(len(categories))
        width = 0.35
        
        axes[3].bar(x - width/2, min_salaries, width, label='Мин зарплата', alpha=0.7)
        axes[3].bar(x + width/2, max_salaries, width, label='Макс зарплата', alpha=0.7)
        axes[3].set_title('Минимальные и максимальные зарплаты', fontsize=12, fontweight='bold')
        axes[3].set_ylabel('Зарплата (руб)', fontsize=10)
        axes[3].set_xticks(x)
        axes[3].set_xticklabels(categories)
        axes[3].legend()
        
        plt.tight_layout()
        plt.savefig('market_comparison.png', dpi=300, bbox_inches='tight')
        plt.show()
        
        return comparison_data
    
    def generate_summary_report(self):
        """Генерация сводного отчета"""
        print("=" * 60)
        print("СВОДНЫЙ ОТЧЕТ ПО АНАЛИЗУ ВАКАНСИЙ")
        print("=" * 60)
        
        tech_stats = self.tech_df['ЗП_средняя'].describe()
        market_stats = self.market_df['ЗП_средняя'].describe()
        
        print(f"\nIT СЕКТОР (Python разработчики):")
        print(f"   • Количество вакансий: {len(self.tech_df)}")
        print(f"   • Средняя зарплата: {tech_stats['mean']:,.0f} руб".replace(',', ' '))
        print(f"   • Медианная зарплата: {tech_stats['50%']:,.0f} руб".replace(',', ' '))
        print(f"   • Минимальная зарплата: {tech_stats['min']:,.0f} руб".replace(',', ' '))
        print(f"   • Максимальная зарплата: {tech_stats['max']:,.0f} руб".replace(',', ' '))
        
        print(f"\nОБЩИЙ РЫНОК ТРУДА:")
        print(f"   • Количество вакансий: {len(self.market_df)}")
        print(f"   • Средняя зарплата: {market_stats['mean']:,.0f} руб".replace(',', ' '))
        print(f"   • Медианная зарплата: {market_stats['50%']:,.0f} руб".replace(',', ' '))
        print(f"   • Минимальная зарплата: {market_stats['min']:,.0f} руб".replace(',', ' '))
        print(f"   • Максимальная зарплата: {market_stats['max']:,.0f} руб".replace(',', ' '))
        
        salary_ratio = tech_stats['mean'] / market_stats['mean']
        print(f"\nВЫВОДЫ:")
        print(f"   • Зарплаты в IT в {salary_ratio:.1f} раз выше, чем в среднем по рынку")
        print(f"   • Разброс зарплат в IT больше: стд {tech_stats['std']:,.0f} vs {market_stats['std']:,.0f}".replace(',', ' '))

# Функция для запуска всего анализа
def run_complete_analysis():
    analyzer = VacancyAnalyzer()
    
    print("Запуск анализа вакансий...")
    print("Загружены файлы: hh_vacancies_tech.csv, hh_vacancies_market.csv")
    
    # Генерируем все графики
    analyzer.plot_salary_comparison()
    analyzer.plot_salary_distribution()
    analyzer.plot_company_analysis()
    analyzer.plot_technology_analysis()
    comparison_data = analyzer.plot_market_comparison()
    
    # Выводим сводный отчет
    analyzer.generate_summary_report()
    
    print(f"\nАнализ завершен! Созданы графики:")
    print("   • salary_comparison.png")
    print("   • salary_distribution.png")
    print("   • company_analysis.png")
    print("   • technology_analysis.png")
    print("   • market_comparison.png")
    
    return analyzer, comparison_data

if __name__ == "__main__":
    # Запуск полного анализа
    analyzer, comparison_data = run_complete_analysis()