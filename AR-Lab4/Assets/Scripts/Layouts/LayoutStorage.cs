using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// <summary>Один сохранённый расклад: набор карт + дата сохранения.</summary>
[Serializable]
public class CardLayout
{
    public string savedAt;
    public List<string> cards = new List<string>();
}

/// <summary>Все сохранённые расклады (то, что лежит в JSON-файле).</summary>
[Serializable]
public class LayoutBook
{
    public List<CardLayout> layouts = new List<CardLayout>();
}

/// <summary>Чтение/запись раскладов в JSON в persistentDataPath.</summary>
public static class LayoutStorage
{
    public const string FileName = "layouts.json";

    public static string FilePath => Path.Combine(Application.persistentDataPath, FileName);

    public static LayoutBook Load()
    {
        try
        {
            if (!File.Exists(FilePath))
                return new LayoutBook();

            string json = File.ReadAllText(FilePath);
            if (string.IsNullOrWhiteSpace(json))
                return new LayoutBook();

            LayoutBook book = JsonUtility.FromJson<LayoutBook>(json);
            if (book == null)
                return new LayoutBook();

            if (book.layouts == null)
                book.layouts = new List<CardLayout>();

            // Убираем null-ы на случай битого/старого файла
            book.layouts.RemoveAll(layout => layout == null);
            foreach (CardLayout layout in book.layouts)
            {
                if (layout.cards == null)
                    layout.cards = new List<string>();
            }

            return book;
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[LayoutStorage] Не удалось прочитать {FilePath}: {e.Message}");
            return new LayoutBook();
        }
    }

    /// <summary>Добавляет расклад в конец списка и сохраняет JSON на диск.</summary>
    public static CardLayout Add(IEnumerable<string> cards)
    {
        var layout = new CardLayout
        {
            savedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
            cards = new List<string>(cards)
        };

        LayoutBook book = Load();
        book.layouts.Add(layout);

        try
        {
            File.WriteAllText(FilePath, JsonUtility.ToJson(book, true));
            Debug.Log($"[LayoutStorage] Расклад сохранён ({layout.cards.Count} карт): {FilePath}");
        }
        catch (Exception e)
        {
            Debug.LogError($"[LayoutStorage] Не удалось записать {FilePath}: {e.Message}");
        }

        return layout;
    }

    public static string GetFolderPath() => Application.persistentDataPath;

    /// <summary>Удаляет расклад по индексу и перезаписывает JSON.</summary>
    public static bool RemoveAt(int index)
    {
        LayoutBook book = Load();

        if (index < 0 || index >= book.layouts.Count)
            return false;

        book.layouts.RemoveAt(index);

        try
        {
            File.WriteAllText(FilePath, JsonUtility.ToJson(book, true));
            Debug.Log($"[LayoutStorage] Расклад #{index + 1} удалён: {FilePath}");
            return true;
        }
        catch (Exception e)
        {
            Debug.LogError($"[LayoutStorage] Не удалось записать {FilePath}: {e.Message}");
            return false;
        }
    }
}
