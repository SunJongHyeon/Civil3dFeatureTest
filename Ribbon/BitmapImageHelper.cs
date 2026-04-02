using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Media.Imaging;

namespace Civil3dFeatureTest.Ribbon
{
    public static class BitmapImageHelper
    {
        /// <summary>
        /// Bitmap 이미지를 BitmapImage로 변환
        /// </summary>
        /// <param name="image">Bitmap 이미지</param>
        /// <param name="width">조정할 폭</param>
        /// <param name="height">조정할 높이</param>
        /// <param name="format">이미지 포맷 (기본값: Png)</param>
        /// <returns>BitmapImage</returns>
        public static BitmapImage ConvertToBitmapImage(Bitmap image, int width = 32, int height = 32, ImageFormat? format = null)
        {
            if (image == null) throw new ArgumentNullException(nameof(image));

            format ??= ImageFormat.Png;

            using (var stream = new MemoryStream())
            {
                image.SetResolution(96.0f, 96.0f);
                image.Save(stream, format);
                stream.Seek(0, SeekOrigin.Begin);

                var bmpImage = new BitmapImage();
                bmpImage.BeginInit();
                bmpImage.StreamSource = stream;
                bmpImage.DecodePixelWidth = width; // 폭 설정
                bmpImage.DecodePixelHeight = height; // 높이 설정
                bmpImage.CacheOption = BitmapCacheOption.OnLoad;
                bmpImage.EndInit();
                bmpImage.Freeze(); // UI 스레드에서 안전하게 사용 가능하도록 설정

                return bmpImage;
            }
        }

        /// <summary>
        /// 이미지 파일 경로에서 BitmapImage 생성
        /// </summary>
        /// <param name="filePath">이미지 파일 경로</param>
        /// <returns>BitmapImage</returns>
        public static BitmapImage LoadBitmapImageFromFile(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath))
                throw new ArgumentException("File path cannot be null or empty.", nameof(filePath));

            var bmpImage = new BitmapImage();
            bmpImage.BeginInit();
            bmpImage.UriSource = new Uri(filePath, UriKind.Absolute);
            bmpImage.CacheOption = BitmapCacheOption.OnLoad;
            bmpImage.EndInit();
            bmpImage.Freeze(); // UI 스레드에서 안전하게 사용 가능하도록 설정
            return bmpImage;
        }
    }
    public static class ImageConverterExtension
    {
        /// <summary>
        /// 바이트 배열을 Bitmap으로 변환
        /// </summary>
        /// <param name="imageData">이미지 데이터</param>
        /// <returns>Bitmap 이미지</returns>
        public static Bitmap ToBitmap(this byte[] imageData)
        {
            if (imageData == null || imageData.Length == 0)
                throw new ArgumentException("Image data cannot be null or empty.", nameof(imageData));

            using (var ms = new MemoryStream(imageData))
            {
                return new Bitmap(ms);
            }
        }
    }
}
