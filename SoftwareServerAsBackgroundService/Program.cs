using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace SoftwareServerAsBackgroundService
{
  internal static class Program
  {
    static async Task Main(string[] args)
    {
      //  .UseWindowsService() -  Този метод само учи програмата да разговаря с Windows Service Manager, но не стартира app-а автоматично.
      //  Това става само с команда "New-Service -Name "PitPileDriving" -BinaryPathName "C:\PIT\Fugro.PIT.Calculation.PileDriving.App.exe" -StartupType Automatic" в PowerShell.
      // След тази команда Windows пуска програмата при всяко включване на компютъра (-StartupType Automatic).
      // Благодарение на .UseWindowsService() програмата казва на Windows, че е тръгнала и при Stop-Service PitPileDriving спира чисто, вместо Windows да я убие след 30 секунди. 

      var builder = Host.CreateDefaultBuilder(args) // <-- Стария синтаксис на .NET 6.0, който създава builder и конфигурира приложението. Новия е var builder = Host.CreateApplicationBuilder(args);
        .UseWindowsService()// <-- Стар синтаксис. Новият е ---> builder.Services.AddWindowsService(); И двете позволяват на .NET Host да интегрира приложението с Windows Service инфраструктурата
                            // Важно: И двата метода настройват Host-а така, че когато приложението е стартирано от Windows Service Control Manager (SCM), то да обработва правилно командите за Start и Stop от SCM
                            // В Debug режим този ред все едно го няма. Чрез него SCM казва на .Net Host-а Спри и той го слуша и спира приложението. Само че като го пусна с F5 т.е. приложението не е
                            // стартирано от SCM и той не може да го управлява, затова то работи като просто конзолно приложение и няма как да приеме cancellationToken от SCM
                            // Какво става ако забравя да добавя този ред? Командата sc.exe start ще стартира приложението, това не е проблем, но когато SCM каже Stop то тогава приложението няма
                            // да спре защото няма как да получи cancellationToken от SCM.
        .ConfigureServices((context, services) =>
        {
					//  services.AddHostedService<MyFtpServerWorker>(); - Тук регистрираш твоя сървър като фонова услуга (BackgroundService)
					// Метода .AddHostedService() казва на самата .NET програма: „когато тръгнеш, стартирай и този клас във фонов режим, а когато спираш, спри и него“.
					// Как става всичко това: Когато .Net host-а стартира (builder = WebApplication.CreateBuilder(args); ---> app = builder.Build(); ---> await app.RunAsync()-тук реално се стартира хоста),
					// той използва една нишка за да обхожда кода. Ние предварително сме казали на .Net host-а какви background услуги искаме да стартира чрез services.AddHostedService метода.
					// Когато нишката стигне до app.RunAsync() вътрешно (без да ние да го виждаме) търси на всеки един регистриран background сървис (може да са повече от един) метода StartAsync(),
					// а той вика ExecuteAsync(), а той вика RunAsync(), който пък се override-ва от Worker класа т.е. истинската бизнес логика е в него. В тази цялата верига няма нищо "ВАЖНО".
					// Важното е следното - В това скрито вътрешно извикване ТРЯБВА ДА ЗНАЕМ ЧЕ ПРЕД АСИНХРОННИЯ МЕТОД ---> ExecuteAsync(_stoppingCts.Token); НЯМА await който да чака завършването на задачата.
					// Flow-а е следният  1.RunAsync() ---> Вътре в него се викат 
					//                                  { 
					//                                     await host.StartAsync(token) ---> ТОЗИ МЕТОД СТАРТИРА ВСИЧКИ РЕГИСТРИРАНИ hosted services чрез метода services.AddHostedService<MyFtpServerWorker>();
					//                                     и не ги чака, а минава на следващия ред т.е.

					//                                     await host.WaitForShutdownAsync(token) ---> този метод спи до Ctrl+C и после вика host.StopAsync. 

					//                                     Когато .Net хоста получи събитие Ctrl+C - (Хостът закача Handler/Event listener за системни сигнали (като:
					//                                     1.Console.KeyPress за Ctrl+C,
					//                                     2.AppDomain.CurrentDomain.ProcessExit / SIGTERM - сигнали от Docker, ако app-а е стартиран в контейнер,
					//                                     3.както и командите на Windows Service Control Manager, когато е активиран).
					//                                     При такъв тип сигнал хостът задейства отмяната на токена (_applicationStoppingCts.Cancel()). 
					//                                  }


					// Нека разгледаме първия метод - действието се развива в този метод:
					// namespace namespace Microsoft.Extensions.Hosting
					//  public virtual Task StartAsync(CancellationToken cancellationToken)
					//    {
					//      _stoppingCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
					//
					//      _executeTask = Task.Run( () => ExecuteAsync(_stoppingCts.Token), _stoppingCts.Token ); <----- Ей тука е магията. Точно тук е махнат await и затова нишката продължава без да чака завършването на задачата.
					//
					//      Какво прави Task.Run(Lambda ф-я) - Изпраща работата към ThreadPool: т.е.взема ламбдата () => ExecuteAsync(...) и я дава на нишка от пула с нишки.
					//      Не блокира StartAsync: самият метод StartAsync не чака ExecuteAsync да приключи. Веднага след Task.Run(...) той стига до return Task.CompletedTask; и приключва,
					//      за да може хостът да продължи стартирането на останалите услуги.
					//				2.Защо няма await вътре в StartAsync?
					//				Ако напишеш await Task.Run(...) вътре в StartAsync, тогава StartAsync ще трябва да изчака ExecuteAsync да свърши(ако ExecuteAsync е безкраен цикъл
					//				while (!stoppingToken.IsCancellationRequested), StartAsync никога няма да приключи и стартирането на хоста ще зацикли / забави).
					//      Затова кодът умишлено прави следното:
					//			Пуска ExecuteAsync чрез Task.Run и запазва референция към задачата в полето _executeTask.
					//      Връща Task.CompletedTask веднага — тоест казва на хоста: „Стартирах фоновата задача, можеш да продължиш напред“.
					//      По - късно при спиране на приложението(StopAsync) хостът използва съхранения _executeTask, за да изчака фоновият цикъл да приключи коректно.
					//
					//
					//      return Task.CompletedTask; <--- Тук симулира че задачата е приключена и връща нишката на Хоста който продължава да изпълнява следващите редове в кода т.е. продължава към await host.WaitForShutdownAsync(token)
					//
					//   } 
					// Още нещо интересно - Чрез Task.Run(() => се стартира нова нишка, което пък означава ето ти нова нишка пусни Background задачата на нея, а с основната нишка продължавай в кода.
					// Т.е. основната нишка на .Net приложението няма да чака Background задачата да приключи, а просто ще я пусне и ще продължи напред.
					//
					// Втория метод WaitForShutdownAsync е описан какво прави на ред 106
					services.AddHostedService<MyFtpServerWorker>();
        });

      var app = builder.Build();
      await app.RunAsync();
			//var app - Тази променлива се нарича ".NET Host". Този обект е обвивка(инфраструктура) която координира живота на приложението т.е.
      // На кратко - Организира стартирането, живота и спирането на приложението. Вътре в него се намира бизнес логиката, която е в BackgroundService класа.

			// Идеята да съществува този .Net host е той да организира стартирането на самото приложение (нещото където да стартира background сървиса, в който пък се намира самата логика за това
			// какво прави приложението), след което да остане жив за да може да поддържа тази рамка/среда, в която живее Background сървиса
			// и да слуша непрестанно за клавишна комбинация Ctrl+C от клавиатурата. След като то я получи ще извика StopAsync метода на Background сървиса
			// за да може той да се спре плавно, а не да бъде убит.

      //.Net Хоста
			//Подрежда стартирането: Конфигурациите, DI контейнера, логовете и услугите в ясен ред.
			//Пуска фоновите услуги: Намира всички регистрирани IHostedService / BackgroundService инстанции(като твоя TCP сървър на порт 44444) и извиква StartAsync на всяка от тях.
			//Държи приложението живо: С await app.RunAsync() хостът остава да чака сигнал за спиране, вместо Main да приключи веднага.
			//Следи за сигнали за спиране: Реагира не само на Ctrl + C(SIGINT), но и на SIGTERM(например при спиране на контейнер / процес) или на команда за спиране от
      //Windows Service Control Manager(когато е конфигуриран като Windows Service).
			//Организира плавното спиране: При сигнал за спиране хостът извиква StopAsync на регистрираните услуги, за да могат да освободят ресурси(сокети, файлове, връзки)
      //и да приключат коректно, преди процесът да излезе.
		}



		// namespace Microsoft.Extensions.Hosting
		// Метода WaitForShutdownAsync прави три неща: 

		// Ред по ред:
		public static async Task WaitForShutdownAsync(this IHost host, CancellationToken token = default)
    {
      //1.взема обекта, който управлява живота на програмата - applicationLifetime
      IHostApplicationLifetime applicationLifetime = host.Services.GetRequiredService<IHostApplicationLifetime>();

      // Това е втори възможен начин за спиране на app-а. 
      // Това не слуша за Ctrl+C, а само за един конкретен начин за спиране на app-а:
      // "Когато този, който стартира хоста, сам му подаде токен с host.RunAsync(token) И ПОСЛЕ САМ ГО ОТМЕНИ. (Но тук ние не го правим - използваме го така app.RunAsync() т.е. без токен.)
      token.Register(state =>
      {
        ((IHostApplicationLifetime)state!).StopApplication();
      },
      applicationLifetime);

      // 2. чака сигнал за спиране - Task.Delay(Timeout.Infinite, …) е безкрайна пауза, която свършва само когато ApplicationStopping бъде отменен.
      // SuppressThrowing прави така, че отменената пауза не хвърля изключение и кодът просто продължава.
      await Task.Delay(Timeout.Infinite, applicationLifetime.ApplicationStopping).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);

      // 3.спира хоста - Вика host.StopAsync, който стига до StopAsync на всеки hosted service.
      // Подава CancellationToken.None нарочно т.е. "Ако спирането е дошло през token, той вече е отменен".
      // С None хостът използва своето време за спиране по подразбиране. Според документацията на.NET то е 30 s.
      await host.StopAsync(CancellationToken.None).ConfigureAwait(false);
    }
  }
}



