using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace PhotoEditor.Core
{
    /// <summary>Альбом — все открытые фотографии и номер выбранной. Это и есть "состояние" программы.</summary>
    public class PhotoAlbum
    {
        private List<Picture> photos = new List<Picture>();   // открытые фотографии
        private int selectedIndex = -1;                        // номер выбранной фотографии

        /// <summary>Список фотографий. Не может быть null.</summary>
        public List<Picture> Photos
        {
            get { return photos; }
            set
            {
                if (value == null)
                    throw new ArgumentException("Список фотографий не может быть null.");
                photos = value;
            }
        }

        /// <summary>Номер выбранной фотографии: от 0 до Photos.Count - 1, или -1, если ничего не выбрано.</summary>
        public int SelectedIndex
        {
            get { return selectedIndex; }
            set
            {
                if (value < -1 || value >= photos.Count)
                    throw new ArgumentException("Нет фотографии с таким номером.");
                selectedIndex = value;
            }
        }

        /// <summary>Создаёт пустой альбом.</summary>
        public PhotoAlbum() { }

        /// <summary>Возвращает выбранную фотографию.</summary>
        public Picture GetSelected()
        {
            if (selectedIndex < 0)
                throw new InvalidOperationException("Фотография не выбрана.");
            return photos[selectedIndex];
        }

        /// <summary>Добавляет фотографию и сразу выбирает её.</summary>
        /// <param name="picture">Добавляемая фотография.</param>
        public void Add(Picture picture)
        {
            if (picture == null) throw new ArgumentNullException(nameof(picture));
            photos.Add(picture);
            SelectedIndex = photos.Count - 1;
        }

        /// <summary>Выбирает фотографию по номеру (с нуля).</summary>
        public void Select(int index)
        {
            if (index < 0)
                throw new ArgumentException("Нет фотографии с таким номером.");
            SelectedIndex = index;
        }
    }

    /// <summary>Сохранение и загрузка альбома.</summary>
    public interface IAlbumStorage
    {
        /// <summary>Сохраняет альбом в файл.</summary>
        void Save(PhotoAlbum album, string path);

        /// <summary>Загружает альбом из файла.</summary>
        PhotoAlbum Load(string path);
    }

    /// <summary>Хранит альбом в файле JSON (сериализация System.Text.Json).</summary>
    public class JsonAlbumStorage : IAlbumStorage
    {
        public void Save(PhotoAlbum album, string path)
        {
            if (album == null) throw new ArgumentNullException(nameof(album));
            string json = JsonSerializer.Serialize(album);
            File.WriteAllText(path, json);
        }

        public PhotoAlbum Load(string path)
        {
            string json = File.ReadAllText(path);
            return JsonSerializer.Deserialize<PhotoAlbum>(json);
        }
    }
}
