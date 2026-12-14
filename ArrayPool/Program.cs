using System.Buffers;
using System.Text;

namespace ArrayPool
{
	internal class Program
	{
		static async Task Main(string[] args)
		{
			// Каква е идеята зад ArrayPool? - Ако многократно в мин/сек трябда да се създава един и същи масив
			// и той да се пълни с данни (както когато се четат данни от stream), вместо той да се създава всеки път, което
			// алокира(създава) ново място в паметта, с помощта на ArrayPool просто той се взема под наем и така паметта е на един и същ адрес
			// и не се алокира ново място в паметта. След като вече не е нужен този масив, той се връща обратно в ArrayPool и може да се използва отново.

			var sourceStream = new MemoryStream(Encoding.UTF8.GetBytes("Hello")); // Стрийм от който ще четем данни
			var destinationStream = new MemoryStream(); // Стрийм в който ще копираме данните

			var DefaultBufferSize = 64 * 1024; // 64KB
			byte[] buffer = ArrayPool<byte>.Shared.Rent(DefaultBufferSize); // Наемаме си масив от ArrayPool, който е с размер 64KB

			try
			{
				int read;
				while ((read = await sourceStream.ReadAsync(buffer.AsMemory(0, buffer.Length))) > 0) // Използваме го многократно 
				{
					await destinationStream.WriteAsync(buffer.AsMemory(0, read));
				}
			}
			finally
			{
				ArrayPool<byte>.Shared.Return(buffer, clearArray: false); // Връщаме масива обратно в ArrayPool
			}
		}
	}
}