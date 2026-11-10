# FIT-002 — Database Setup & Entity Framework Core

**პროექტი:** FitPlanner API  
**ეტაპი:** 2.1 — მონაცემთა შენახვის საფუძვლები  



## მიზანი

არსებული `FitPlanner.Api` პროექტი დაუკავშირე **SQL Server** მონაცემთა ბაზას **Entity Framework Core**-ის გამოყენებით. შექმენი პირველი მონაცემთა მოდელი და Migration, რომ API-ს მონაცემების შენახვისთვის საფუძველი ჰქონდეს.

ამ ეტაპზე **Controller-ების ან CRUD Endpoint-ების დამატება არ არის საჭირო** — ისინი შემდეგ Ticket-ში იქნება.

## ბიზნესკონტექსტი

FitPlanner-ს მომავალში უნდა შეეძლოს მომხმარებლის ფიზიკური მონაცემების შენახვა. პირველ ეტაპზე შევქმნით პროფილის მოდელს; **ანგარიშის რეგისტრაცია და ავტორიზაცია ჯერ არ გვჭირდება**.

## დავალება

### ნაწილი A — SQL Server და EF Core

1. მოამზადე ლოკალური SQL Server გარემო (მაგ., SQL Server Developer/Express ან LocalDB).
2. არსებულ Web API პროექტში დაამატე SQL Server-ისთვის საჭირო EF Core პაკეტები.
3. გაარკვიე, რისთვის გამოიყენება ORM და რით განსხვავდება Entity Framework Core პირდაპირ SQL Query-ების წერიდან.
4. Connection String განათავსე შესაბამის კონფიგურაციაში. რეალური პაროლები ან სხვა საიდუმლო მონაცემები Git-ში **არ უნდა მოხვდეს**; საჭიროების შემთხვევაში გამოიყენე User Secrets.

### ნაწილი B — UserProfile მოდელი

შექმენი `UserProfile` Entity შემდეგი მონაცემებით:

| Property | C# ტიპი | შენიშვნა |
|---|---|---|
| `Id` | `Guid` | Primary Key |
| `DisplayName` | `string` | მომხმარებლის საჩვენებელი სახელი |
| `DateOfBirth` | `DateOnly` | დაბადების თარიღი |
| `HeightCm` | `decimal` | სიმაღლე სანტიმეტრებში |
| `WeightKg` | `decimal` | წონა კილოგრამებში |
| `ActivityLevel` | `ActivityLevel` enum | აქტივობის დონე |
| `BodyFatPercentage` | `decimal?` | არ არის სავალდებულო |

`ActivityLevel` Enum-ს ჰქონდეს შემდეგი მნიშვნელობები: `Sedentary`, `LightlyActive`, `ModeratelyActive`, `VeryActive`.

> `UserProfile` ამ ეტაპზე **არ არის** Authentication-ის მომხმარებელი. მომავალში მას ავტორიზებულ ანგარიშს დავუკავშირებთ. ჯერ ნუ შექმნი თვითნაკეთ Password ან Token ველებს.

### ნაწილი C — DbContext და Migration

1. შექმენი კლასი `FitPlannerDbContext`, რომელიც მემკვიდრეობით მიიღებს `DbContext`-ს.
2. დაამატე `DbSet<UserProfile>`.
3. დაარეგისტრირე DbContext `Program.cs`-ში Dependency Injection-ით.
4. შექმენი პირველი EF Core Migration.
5. გამოიყენე Migration მონაცემთა ბაზაზე და გადაამოწმე, რომ `UserProfiles` ცხრილი შეიქმნა შესაბამისი სვეტებით.
6. `Migrations` ფაილები შეინახე Repository-ში.

## Acceptance Criteria

- [ ] ASP.NET Core API კვლავ უშეცდომოდ იბილდება და ეშვება.
- [ ] SQL Server-თან დაკავშირება მუშაობს ლოკალურად.
- [ ] `UserProfile` და `ActivityLevel` აღწერილია შეთანხმებული ტიპებით.
- [ ] DbContext რეგისტრირებულია Dependency Injection-ში.
- [ ] პირველი Migration წარმატებით შესრულდა.
- [ ] SQL Server-ში ჩანს `UserProfiles` ცხრილი, `Id` არის Primary Key.
- [ ] `BodyFatPercentage` მონაცემთა ბაზაში nullable ველია.
- [ ] Git-ში არ მოხვედრილა პაროლები ან სხვა საიდუმლო მონაცემები.
- [ ] README-ში აღწერილია ლოკალური მონაცემთა ბაზის გამართვისა და Migration-ის გაშვების ნაბიჯები.

## კითხვები Code Review-სთვის

1. რა არის Entity და რა არის DbContext?
2. რა ფუნქცია აქვს `DbSet<UserProfile>`-ს?
3. რა განსხვავებაა `Guid`-სა და `int` Primary Key-ს შორის?
4. რას აკეთებს Migration? რით განსხვავდება Migration-ის შექმნა და მისი მონაცემთა ბაზაზე გამოყენება?
5. რატომ არის `BodyFatPercentage` nullable?
6. რატომ არ უნდა შევინახოთ Connection String-ში ჩაწერილი პაროლი Git-ში?
7. რა მოხდება, თუ `UserProfile` მოდელს ახალ Property-ს დაუმატებ, მაგრამ Migration-ს არ შექმნი?

## ჩასაბარებელი შედეგი

- Git Commit ან Pull Request, რომელიც მოიცავს Entity-ს, DbContext-სა და Migration-ს;
- SQL Server-ში შექმნილი ცხრილის დემონსტრაცია;
- README-ის განახლებული ინსტრუქცია;
- მოკლე Code Review.

---

**შემდეგი Ticket:** FIT-003 — Profile Creation & Reading. მიიღე მხოლოდ ამ Ticket-ის დამტკიცების შემდეგ.
