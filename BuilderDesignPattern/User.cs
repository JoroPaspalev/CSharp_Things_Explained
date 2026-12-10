
namespace BuilderDesignPattern
{	
	public class User
	{
		public string? Name { get; private set; }
		public string? Email { get; private set; }
		public string? Phone { get; private set; }
		public string? Address { get; private set; }

		// Как работи показаният код:
		// Скрит конструктор(private User(Builder builder)): Потребителят на кода не може да създаде User директно
		// с new User(...), а трябва да мине през Builder.
		// Вложен Builder клас: Съдържа полетата (name, email, phone, address) и методи за верижно задаване
		// (setName, setEmail и т.н.), които връщат this за по-удобен синтаксис(fluent стил).
		// Достъп до private член-променливи: Тъй като Builder е вътре в User, той има директен достъп до
		// private полетата на builder при създаването на инстанцията на User
		private User(Builder builder)
		{
			Name = builder.Name;
			Email = builder.Email;
			Phone = builder.Phone;
			Address = builder.Address;
		}

		// Тук е показан класически пример за Builder pattern,
		// реализиран чрез вложен клас (Builder) вътре в основния клас (User).
		// Това е един от най-нагледните примери кога вложен клас има реална полза
		// — когато Builder-ът е тясно обвързан с конструирането на точно този обект и няма самостоятелен смисъл извън него.

		// Вложеният клас (inner class) в C# има смисъл само в няколко конкретни ситуации — в останалите случаи
		// е по-добре класовете да са отделни, за да не се усложнява кодът излишно.
		// 1. Когато вложеният клас трябва да пипа private полета на външния -  Например при Builder pattern — User.Builder
		// може директно да задава private свойства на User по време на конструирането, без да се налага тези свойства
		// да стават public или internal за останалата част от проекта.
		public class Builder
		{
			internal string? Name { get; private set; }
			internal string? Email { get; private set; }
			internal string? Phone { get; private set; }
			internal string? Address { get; private set; }

			public Builder SetName(string name)
			{
				Name = name;
				return this;
			}

			public Builder SetEmail(string email)
			{
				Email = email;
				return this;
			}

			public Builder SetPhone(string phone)
			{
				Phone = phone;
				return this;
			}

			public Builder SetAddress(string address)
			{
				Address = address;
				return this;
			}

			public User Build()
			{
				return new User(this);
			}
		}
	}
}
