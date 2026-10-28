using System.IO;
using QRCoder;
using QRCoder.Exceptions;
using SkiaSharp;
using ZXing;
using ZXing.SkiaSharp;

namespace ServiceLib.Common;

public class QRCodeUtils
{
	public static byte[]? GenQRCode(string? url)
	{
		if (url.IsNullOrEmpty())
		{
			return null;
		}
		using QRCodeGenerator qRCodeGenerator = new QRCodeGenerator();
		DataTooLongException ex = null;
		QRCodeGenerator.ECCLevel[] array = new QRCodeGenerator.ECCLevel[4]
		{
			QRCodeGenerator.ECCLevel.H,
			QRCodeGenerator.ECCLevel.Q,
			QRCodeGenerator.ECCLevel.M,
			QRCodeGenerator.ECCLevel.L
		};
		foreach (QRCodeGenerator.ECCLevel eccLevel in array)
		{
			try
			{
				using QRCodeData data = qRCodeGenerator.CreateQrCode(url, eccLevel);
				using PngByteQRCode pngByteQRCode = new PngByteQRCode(data);
				return pngByteQRCode.GetGraphic(20);
			}
			catch (DataTooLongException ex2)
			{
				ex = ex2;
			}
			catch
			{
				throw;
			}
		}
		if (ex != null)
		{
			throw ex;
		}
		return null;
	}

	public static string? ParseBarcode(string? fileName)
	{
		if (fileName == null || !File.Exists(fileName))
		{
			return null;
		}
		try
		{
			return ReaderBarcode(SKBitmap.FromImage(SKImage.FromEncodedData(fileName)));
		}
		catch
		{
		}
		return null;
	}

	public static string? ParseBarcode(byte[]? bytes)
	{
		try
		{
			return ReaderBarcode(SKBitmap.Decode(bytes));
		}
		catch
		{
		}
		return null;
	}

	private static string? ReaderBarcode(SKBitmap? bitmap)
	{
		BarcodeReader barcodeReader = new BarcodeReader();
		Result result = barcodeReader.Decode(bitmap);
		if (result != null && result.Text.IsNotEmpty())
		{
			return result.Text;
		}
		return barcodeReader.Decode(FlipBitmap(bitmap))?.Text;
	}

	private static SKBitmap FlipBitmap(SKBitmap bmp)
	{
		SKBitmap sKBitmap = new SKBitmap(bmp.Width, bmp.Height, bmp.Info.ColorType, bmp.Info.AlphaType);
		using SKCanvas sKCanvas = new SKCanvas(sKBitmap);
		sKCanvas.Translate(bmp.Width, 0f);
		sKCanvas.Scale(-1f, 1f);
		sKCanvas.DrawBitmap(bmp, 0f, 0f);
		return sKBitmap;
	}
}
