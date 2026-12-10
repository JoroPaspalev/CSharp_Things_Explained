
namespace BuilderDesignPattern
{
	public class Program
	{
		static void Main(string[] args)
		{
			// Използване на BuilderDesignPattern
			// Понеже Builder е вложен клас (nested class) вътре в User, до него се стига през името
			// на външния клас с точка: User.Builder.
			// Точката в new User.Builder() означава, а че типът/класа Builder се намира в пространството
			// на имената на User (вложен е вътре в него).
			var user = new User.Builder()
										.SetName("Иван")
										.SetEmail("ivan@example.com")
										.SetPhone("0888123456")
										.Build();

			// Това:
			// new User.Builder()
			//				 .SetName("Иван")
			// е същото като това 
			// var builder = new User.Builder();
			// builder.SetName("Иван");
			// Разликата е, че вместо да слагаш междинна променлива builder,
			// веднага върху резултата от new User.Builder() слагаш точка и викаш .SetName("Иван").

			// защо можеш да продължиш веригата по-нататък (.SetEmail(...), .Build())?
			// Защото самият метод SetName(...) в края си прави return this; — тоест връща обратно същия обект Builder.
			// Така след .SetName("Иван") вляво от следващата точка отново стои инстанция на Builder и можеш да
			// навързваш още методи един след друг(това се нарича fluent interface / верижно извикване).

		}
	}
}
