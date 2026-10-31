using System.Collections; // Импорт для работы с коллекциями
using System.Reflection; // Импорт для рефлексии свойств
using System.Text; // Импорт для StringBuilder
using System.Text.RegularExpressions; // Импорт для регулярных выражений

namespace MyServer.Framework.Template; // Пространство имён библиотеки

/// <summary>
/// Реализация HTML-шаблонизатора с поддержкой подстановок ${}, условий $if/$else/$endif и циклов $foreach/$endfor.
/// </summary>
public class HtmlTemplateRenderer : IHtmlTemplateRenderer // Класс реализует интерфейс
{
    // Регулярное выражение для поиска переменных вида ${property.path}
    private static readonly Regex VariableRegex = new(@"\$\{\s*([a-zA-Z_][a-zA-Z0-9_.]*)\s*\}", RegexOptions.Compiled); // Компилируемый regex для переменных

    // Регулярные выражения для управляющих конструкций
    private static readonly Regex IfRegex = new(@"\$if\s*\(\s*(.+?)\s*\)", RegexOptions.Compiled | RegexOptions.IgnoreCase); // Regex для $if(condition)
    private static readonly Regex ElseRegex = new(@"\$else", RegexOptions.Compiled | RegexOptions.IgnoreCase); // Regex для $else
    private static readonly Regex EndIfRegex = new(@"\$endif", RegexOptions.Compiled | RegexOptions.IgnoreCase); // Regex для $endif
    private static readonly Regex ForEachRegex = new(@"\$foreach\s*\(\s*(\w+)\s+in\s+([a-zA-Z_][a-zA-Z0-9_.]*)\s*\)", RegexOptions.Compiled | RegexOptions.IgnoreCase); // Regex для $foreach
    private static readonly Regex EndForRegex = new(@"\$endfor", RegexOptions.Compiled | RegexOptions.IgnoreCase); // Regex для $endfor

    /// <inheritdoc/>
    public string RenderFromString(string htmlTemplate, object dataModel) // Метод рендера из строки
    {
        if (string.IsNullOrEmpty(htmlTemplate)) // Проверка на пустой шаблон
            return string.Empty; // Возврат пустой строки

        if (dataModel == null) // Проверка на null модель
            return htmlTemplate; // Возврат исходного шаблона

        return ProcessTemplate(htmlTemplate, dataModel); // Запуск обработки
    }

    /// <inheritdoc/>
    public string RenderFromFile(string filePath, object dataModel) // Метод рендера из файла
    {
        string template = File.ReadAllText(filePath); // Чтение файла шаблона
        return RenderFromString(template, dataModel); // Рендер из прочитанной строки
    }

    /// <inheritdoc/>
    public string RenderToFile(string inputFilePath, string outputFilePath, object dataModel) // Метод рендера в файл
    {
        string result = RenderFromFile(inputFilePath, dataModel); // Получение результата рендера
        File.WriteAllText(outputFilePath, result); // Запись результата в выходной файл
        return result; // Возврат результата
    }

    // Основной метод обработки шаблона
    private string ProcessTemplate(string template, object context) // Рекурсивная обработка
    {
        string processed = ProcessControlStructures(template, context); // Сначала обрабатываем if и foreach
        processed = ProcessVariables(processed, context); // Затем подставляем переменные
        return processed; // Возврат обработанного текста
    }

    // Обработка управляющих конструкций с учётом вложенности
    private string ProcessControlStructures(string template, object context) // Поиск и обработка конструкций
    {
        int position = 0; // Текущая позиция сканирования
        var result = new StringBuilder(); // Построитель результата

        while (position < template.Length) // Пока не конец строки
        {
            var ifMatch = IfRegex.Match(template, position); // Поиск $if
            var forMatch = ForEachRegex.Match(template, position); // Поиск $foreach

            Match? nextMatch = null; // Ближайшее совпадение
            bool isIf = false; // Флаг типа конструкции

            if (ifMatch.Success && (!forMatch.Success || ifMatch.Index < forMatch.Index)) // Если if ближе
            {
                nextMatch = ifMatch; // Выбираем if
                isIf = true; // Устанавливаем флаг
            }
            else if (forMatch.Success) // Иначе если есть foreach
            {
                nextMatch = forMatch; // Выбираем foreach
                isIf = false; // Сбрасываем флаг
            }

            if (nextMatch == null || nextMatch.Index < position) // Если конструкций нет
            {
                result.Append(template.Substring(position)); // Добавляем остаток текста
                break; // Выходим из цикла
            }

            result.Append(template.Substring(position, nextMatch.Index - position)); // Добавляем текст до конструкции

            if (isIf) // Если это if
            {
                var (processedBlock, newPos) = ProcessIfBlock(template, nextMatch, context); // Обрабатываем блок if
                result.Append(processedBlock); // Добавляем результат блока
                position = newPos; // Обновляем позицию
            }
            else // Иначе foreach
            {
                var (processedBlock, newPos) = ProcessForEachBlock(template, nextMatch, context); // Обрабатываем блок foreach
                result.Append(processedBlock); // Добавляем результат
                position = newPos; // Обновляем позицию
            }
        }

        return result.ToString(); // Возвращаем собранный результат
    }

    // Обработка блока $if
    private (string result, int newPosition) ProcessIfBlock(string template, Match ifMatch, object context) // Разбор if/else/endif
    {
        int startContent = ifMatch.Index + ifMatch.Length; // Позиция после условия
        int elsePos = -1; // Позиция $else
        int endPos = -1; // Позиция $endif
        int nesting = 1; // Уровень вложенности
        int searchPos = startContent; // Позиция поиска

        while (searchPos < template.Length && nesting > 0) // Поиск закрывающих тегов
        {
            var nextIf = IfRegex.Match(template, searchPos); // Следующий if
            var nextElse = ElseRegex.Match(template, searchPos); // Следующий else
            var nextEnd = EndIfRegex.Match(template, searchPos); // Следующий endif
            var nextFor = ForEachRegex.Match(template, searchPos); // Следующий foreach (для вложенности)

            int minIndex = int.MaxValue; // Минимальный индекс
            string tagType = ""; // Тип тега

            if (nextIf.Success && nextIf.Index < minIndex) { minIndex = nextIf.Index; tagType = "if"; } // Обновляем если if ближе
            if (nextElse.Success && nextElse.Index < minIndex && nesting == 1) { minIndex = nextElse.Index; tagType = "else"; } // Else только на верхнем уровне
            if (nextEnd.Success && nextEnd.Index < minIndex) { minIndex = nextEnd.Index; tagType = "endif"; } // Endif
            if (nextFor.Success && nextFor.Index < minIndex) { minIndex = nextFor.Index; tagType = "for"; } // Foreach

            if (minIndex == int.MaxValue) break; // Ничего не нашли

            if (tagType == "if" || tagType == "for") // Увеличиваем вложенность
            {
                nesting++; // +1
                searchPos = minIndex + 1; // Двигаемся дальше
            }
            else if (tagType == "endif") // Закрытие if
            {
                nesting--; // -1
                if (nesting == 0) // Нашли соответствующий
                {
                    endPos = minIndex; // Запоминаем позицию
                    break; // Выходим
                }
                searchPos = minIndex + 1; // Продолжаем
            }
            else if (tagType == "else" && nesting == 1) // Нашли else на нашем уровне
            {
                elsePos = minIndex; // Запоминаем
                searchPos = minIndex + nextElse.Length; // Двигаемся за else
            }
            else
            {
                searchPos = minIndex + 1; // Пропускаем
            }
        }

        if (endPos == -1) endPos = template.Length; // Если не нашли конец

        string trueBlock = elsePos > 0 // Блок true
            ? template.Substring(startContent, elsePos - startContent) // До else
            : template.Substring(startContent, endPos - startContent); // До endif

        string falseBlock = elsePos > 0 // Блок false
            ? template.Substring(elsePos + ElseRegex.Match(template, elsePos).Length, endPos - (elsePos + ElseRegex.Match(template, elsePos).Length))
            : ""; // Пустой если нет else

        string condition = ifMatch.Groups[1].Value.Trim(); // Текст условия
        bool conditionResult = EvaluateCondition(condition, context); // Оценка условия

        string selected = conditionResult ? trueBlock : falseBlock; // Выбор ветки
        string processed = ProcessTemplate(selected, context); // Рекурсивная обработка выбранной ветки

        int newPosition = endPos + EndIfRegex.Match(template, endPos).Length; // Позиция после endif
        return (processed, newPosition); // Возврат результата и новой позиции
    }

    // Обработка блока $foreach
    private (string result, int newPosition) ProcessForEachBlock(string template, Match forMatch, object context) // Разбор foreach/endfor
    {
        string itemName = forMatch.Groups[1].Value; // Имя переменной итерации
        string collectionPath = forMatch.Groups[2].Value; // Путь к коллекции

        int startContent = forMatch.Index + forMatch.Length; // Начало тела цикла
        int endPos = -1; // Позиция $endfor
        int nesting = 1; // Вложенность
        int searchPos = startContent; // Позиция поиска

        while (searchPos < template.Length && nesting > 0) // Поиск endfor
        {
            var nextFor = ForEachRegex.Match(template, searchPos); // Следующий foreach
            var nextEnd = EndForRegex.Match(template, searchPos); // Следующий endfor
            var nextIf = IfRegex.Match(template, searchPos); // Следующий if

            int minIndex = int.MaxValue; // Мин индекс
            string tagType = ""; // Тип

            if (nextFor.Success && nextFor.Index < minIndex) { minIndex = nextFor.Index; tagType = "for"; } // Foreach
            if (nextEnd.Success && nextEnd.Index < minIndex) { minIndex = nextEnd.Index; tagType = "endfor"; } // Endfor
            if (nextIf.Success && nextIf.Index < minIndex) { minIndex = nextIf.Index; tagType = "if"; } // If

            if (minIndex == int.MaxValue) break; // Не нашли

            if (tagType == "for" || tagType == "if") // Увеличиваем вложенность
            {
                nesting++; // +1
                searchPos = minIndex + 1; // Далее
            }
            else if (tagType == "endfor") // Закрытие
            {
                nesting--; // -1
                if (nesting == 0) // Соответствующий
                {
                    endPos = minIndex; // Запоминаем
                    break; // Выход
                }
                searchPos = minIndex + 1; // Продолжаем
            }
            else
            {
                searchPos = minIndex + 1; // Пропуск
            }
        }

        if (endPos == -1) endPos = template.Length; // Если не нашли

        string loopBody = template.Substring(startContent, endPos - startContent); // Тело цикла

        object? collectionObj = GetPropertyValue(context, collectionPath); // Получаем коллекцию
        var resultBuilder = new StringBuilder(); // Построитель результата цикла

        if (collectionObj is IEnumerable enumerable && collectionObj is not string) // Если это коллекция (не строка)
        {
            foreach (var item in enumerable) // Для каждого элемента
            {
                string processedBody = ProcessTemplate(loopBody, CreateContext(context, itemName, item!)); // Обработка тела с новым контекстом
                resultBuilder.Append(processedBody); // Добавляем результат итерации
            }
        }

        int newPosition = endPos + EndForRegex.Match(template, endPos).Length; // Позиция после endfor
        return (resultBuilder.ToString(), newPosition); // Возврат
    }

    // Создание контекста для итерации цикла
    private object CreateContext(object parentContext, string itemName, object item) // Обёртка контекста
    {
        return new TemplateContext(parentContext, itemName, item); // Возврат специального контекста
    }

    // Подстановка переменных ${}
    private string ProcessVariables(string template, object context) // Замена переменных
    {
        return VariableRegex.Replace(template, match => // Замена по regex
        {
            string path = match.Groups[1].Value; // Путь к свойству
            object? value = GetPropertyValue(context, path); // Получение значения
            return value?.ToString() ?? string.Empty; // Строковое представление или пусто
        });
    }

    // Оценка условия
    private bool EvaluateCondition(string condition, object context) // Простая оценка == или truthy
    {
        condition = condition.Trim(); // Обрезка пробелов

        var eqMatch = Regex.Match(condition, @"(.+?)\s*==\s*(.+)"); // Поиск ==
        if (eqMatch.Success) // Если есть сравнение
        {
            string leftPath = eqMatch.Groups[1].Value.Trim(); // Левая часть
            string rightValue = eqMatch.Groups[2].Value.Trim().Trim('\'', '"'); // Правая часть без кавычек

            object? left = GetPropertyValue(context, leftPath); // Значение слева
            if (left == null) return false; // Null = false

            if (bool.TryParse(rightValue, out bool boolRight)) // Если правая bool
                return left is bool lb && lb == boolRight; // Сравнение bool

            if (int.TryParse(rightValue, out int intRight)) // Если int
                return Convert.ToInt32(left) == intRight; // Сравнение чисел

            return left.ToString()?.Equals(rightValue, StringComparison.OrdinalIgnoreCase) ?? false; // Строковое сравнение
        }

        object? val = GetPropertyValue(context, condition); // Просто свойство
        if (val is bool b) return b; // Bool как есть
        if (val is int i) return i != 0; // Int != 0
        if (val is string s) return !string.IsNullOrEmpty(s); // Непустая строка
        return val != null; // Любой не-null
    }

    // Получение значения по пути свойств
    private object? GetPropertyValue(object? obj, string path) // Рекурсивный доступ к свойствам
    {
        if (obj == null || string.IsNullOrEmpty(path)) // Проверки
            return null; // Null

        var parts = path.Split('.'); // Разбиваем путь по точкам
        object? current = obj; // Текущий объект

        foreach (var part in parts) // Для каждой части пути
        {
            if (current == null) return null; // Если null - выход

            if (current is TemplateContext tc) // Если контекст цикла
            {
                if (tc.ItemName.Equals(part, StringComparison.OrdinalIgnoreCase)) // Если имя переменной цикла
                {
                    current = tc.Item; // Берём элемент
                    continue; // Далее
                }
                current = GetPropertyFromObject(tc.Parent, part) ?? GetPropertyFromObject(tc.Item, part); // Пробуем родителя или элемент
                continue; // Далее
            }

            if (current is IDictionary dict) // Если словарь
            {
                var key = dict.Keys.Cast<object>().FirstOrDefault(k => k.ToString()?.Equals(part, StringComparison.OrdinalIgnoreCase) == true); // Case-insensitive поиск ключа
                current = key != null ? dict[key] : null; // Получаем значение
                continue; // Далее
            }

            current = GetPropertyFromObject(current, part); // Через рефлексию
        }

        return current; // Итоговое значение
    }

    // Получение свойства/поля через рефлексию
    private object? GetPropertyFromObject(object? obj, string propertyName) // Рефлексия
    {
        if (obj == null) return null; // Null

        var type = obj.GetType(); // Тип объекта
        var prop = type.GetProperty(propertyName, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase); // Поиск свойства
        if (prop != null) // Если нашли
            return prop.GetValue(obj); // Возвращаем значение

        var field = type.GetField(propertyName, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase); // Поиск поля
        return field?.GetValue(obj); // Возвращаем значение поля или null
    }

    // Внутренний класс контекста цикла
    private class TemplateContext // Обёртка для поддержки переменной цикла + родительского контекста
    {
        public object Parent { get; } // Родительский контекст
        public string ItemName { get; } // Имя переменной итерации
        public object Item { get; } // Текущий элемент

        public TemplateContext(object parent, string itemName, object item) // Конструктор
        {
            Parent = parent; // Сохраняем родителя
            ItemName = itemName; // Сохраняем имя
            Item = item; // Сохраняем элемент
        }
    }
}
