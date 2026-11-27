using System;
using System.Drawing;
using System.Drawing.Imaging;

namespace PhotoEditor.Core
{
    /// <summary>
    /// Фотография: имя, размеры и пиксели.
    /// Каждый пиксель хранится как одно число int (цвет в формате ARGB),
    /// пиксели идут построчно: индекс пикселя (x, y) = y * Width + x.
    /// </summary>
    public class Picture
    {
        private string name = "Без имени";   // имя фотографии
        private int width = 1;               // ширина в пикселях
        private int height = 1;              // высота в пикселях
        private int[] pixels = new int[1];   // пиксели (цвета в формате ARGB)

        /// <summary>Имя фотографии. Не может быть пустым.</summary>
        public string Name
        {
            get { return name; }
            set
            {
                if (string.IsNullOrWhiteSpace(value))
                    throw new ArgumentException("Имя фотографии не может быть пустым.");
                name = value;
            }
        }

        /// <summary>Ширина в пикселях. Должна быть больше нуля.</summary>
        public int Width
        {
            get { return width; }
            set
            {
                if (value <= 0)
                    throw new ArgumentException("Ширина должна быть больше нуля.");
                width = value;
            }
        }

        /// <summary>Высота в пикселях. Должна быть больше нуля.</summary>
        public int Height
        {
            get { return height; }
            set
            {
                if (value <= 0)
                    throw new ArgumentException("Высота должна быть больше нуля.");
                height = value;
            }
        }

        /// <summary>Пиксели (цвета в формате ARGB). Массив не может быть пустым.</summary>
        public int[] Pixels
        {
            get { return pixels; }
            set
            {
                if (value == null || value.Length == 0)
                    throw new ArgumentException("Массив пикселей не может быть пустым.");
                pixels = value;
            }
        }

        /// <summary>Конструктор без параметров — нужен для загрузки из JSON.</summary>
        public Picture() { }

        /// <summary>Создаёт белую картинку заданного размера.</summary>
        /// <param name="name">Имя фотографии.</param>
        /// <param name="width">Ширина (больше нуля).</param>
        /// <param name="height">Высота (больше нуля).</param>
        public Picture(string name, int width, int height)
        {
            Name = name;
            Width = width;
            Height = height;
            Pixels = new int[width * height];
            for (int i = 0; i < Pixels.Length; i++)
                Pixels[i] = Color.White.ToArgb();
        }

        /// <summary>Возвращает цвет пикселя.</summary>
        public Color GetPixel(int x, int y)
        {
            CheckPoint(x, y);
            return Color.FromArgb(Pixels[y * Width + x]);
        }

        /// <summary>Меняет цвет одного пикселя.</summary>
        public void SetPixel(int x, int y, Color color)
        {
            CheckPoint(x, y);
            Pixels[y * Width + x] = color.ToArgb();
        }

        private void CheckPoint(int x, int y)
        {
            if (x < 0 || y < 0 || x >= Width || y >= Height)
                throw new ArgumentException($"Точка ({x}, {y}) за пределами картинки {Width}x{Height}.");
        }

        /// <summary>Обрезает картинку: оставляет прямоугольник с левым верхним углом (x, y).</summary>
        /// <param name="x">Левая граница области.</param>
        /// <param name="y">Верхняя граница области.</param>
        /// <param name="cropWidth">Ширина области.</param>
        /// <param name="cropHeight">Высота области.</param>
        public void Crop(int x, int y, int cropWidth, int cropHeight)
        {
            if (cropWidth <= 0 || cropHeight <= 0 || x < 0 || y < 0 || x + cropWidth > Width || y + cropHeight > Height)
                throw new ArgumentException("Область обрезки выходит за пределы картинки.");

            int[] result = new int[cropWidth * cropHeight];
            for (int row = 0; row < cropHeight; row++)
                for (int col = 0; col < cropWidth; col++)
                    result[row * cropWidth + col] = Pixels[(y + row) * Width + (x + col)];

            Pixels = result;
            Width = cropWidth;
            Height = cropHeight;
        }

        /// <summary>Поворачивает картинку на 90° по часовой стрелке.</summary>
        public void RotateRight()
        {
            int newWidth = Height, newHeight = Width;
            int[] result = new int[Pixels.Length];
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                {
                    // пиксель (x, y) переходит в (Height - 1 - y, x)
                    int newX = Height - 1 - y, newY = x;
                    result[newY * newWidth + newX] = Pixels[y * Width + x];
                }

            Pixels = result;
            Width = newWidth;
            Height = newHeight;
        }

        /// <summary>Применяет фильтр ко всем пикселям.</summary>
        public void ApplyFilter(IFilter filter)
        {
            if (filter == null) throw new ArgumentNullException(nameof(filter));
            for (int i = 0; i < Pixels.Length; i++)
                Pixels[i] = filter.Apply(Color.FromArgb(Pixels[i])).ToArgb();
        }

        /// <summary>Пишет на картинке текст.</summary>
        public void AddText(string text, int x, int y, Color color, int fontSize)
        {
            if (string.IsNullOrWhiteSpace(text)) throw new ArgumentException("Текст не может быть пустым.");
            if (fontSize <= 0) throw new ArgumentException("Размер шрифта должен быть больше нуля.");
            using (Bitmap bitmap = ToBitmap())
            {
                using (Graphics g = Graphics.FromImage(bitmap))
                using (Font font = new Font("Arial", fontSize, FontStyle.Bold))
                using (Brush brush = new SolidBrush(color))
                {
                    g.DrawString(text, font, brush, x, y);
                }
                CopyFrom(bitmap);
            }
        }

        /// <summary>
        /// Коллаж: ставит две картинки рядом (слева first, справа second) и возвращает новую картинку.
        /// </summary>
        public static Picture MakeCollage(Picture first, Picture second)
        {
            if (first == null || second == null) throw new ArgumentNullException("Для коллажа нужны две фотографии.");
            Picture result = new Picture("Коллаж", first.Width + second.Width, Math.Max(first.Height, second.Height));
            result.Paste(first, 0, 0);
            result.Paste(second, first.Width, 0);
            return result;
        }

        /// <summary>Вставляет другую картинку в точку (left, top).</summary>
        public void Paste(Picture other, int left, int top)
        {
            if (other == null) throw new ArgumentNullException(nameof(other));
            for (int y = 0; y < other.Height; y++)
                for (int x = 0; x < other.Width; x++)
                    if (left + x < Width && top + y < Height)
                        Pixels[(top + y) * Width + left + x] = other.Pixels[y * other.Width + x];
        }

        /// <summary>Копия картинки.</summary>
        public Picture Clone()
        {
            return new Picture { Name = Name, Width = Width, Height = Height, Pixels = (int[])Pixels.Clone() };
        }

        // ---------- преобразование в Bitmap и обратно (для файлов и надписей) ----------

        /// <summary>Создаёт Bitmap с теми же пикселями.</summary>
        public Bitmap ToBitmap()
        {
            Bitmap bitmap = new Bitmap(Width, Height, PixelFormat.Format32bppArgb);
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                    bitmap.SetPixel(x, y, Color.FromArgb(Pixels[y * Width + x]));
            return bitmap;
        }

        private void CopyFrom(Bitmap bitmap)
        {
            Width = bitmap.Width;
            Height = bitmap.Height;
            Pixels = new int[Width * Height];
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                    Pixels[y * Width + x] = bitmap.GetPixel(x, y).ToArgb();
        }

        /// <summary>Наибольшая сторона картинки при загрузке (большие фото уменьшаются).</summary>
        public const int MaxSize = 800;

        /// <summary>Загружает картинку из файла (jpg, png, bmp). Большие фото уменьшаются до MaxSize.</summary>
        public static Picture Load(string path)
        {
            using (Bitmap original = new Bitmap(path))
            {
                double k = Math.Min(1.0, (double)MaxSize / Math.Max(original.Width, original.Height));
                int w = Math.Max(1, (int)(original.Width * k)), h = Math.Max(1, (int)(original.Height * k));
                using (Bitmap bitmap = new Bitmap(original, w, h))
                {
                    Picture picture = new Picture { Name = System.IO.Path.GetFileName(path) };
                    picture.CopyFrom(bitmap);
                    return picture;
                }
            }
        }

        /// <summary>Сохраняет картинку в файл PNG.</summary>
        public void Save(string path)
        {
            using (Bitmap bitmap = ToBitmap())
                bitmap.Save(path, ImageFormat.Png);
        }

        public override string ToString() => $"{Name} ({Width}x{Height})";
    }
}
