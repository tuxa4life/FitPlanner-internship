# FIT-005 — ASP.NET Core Identity & User Registration

**პროექტი:** FitPlanner API  
**ეტაპი:** 3.1 — Authentication-ის საფუძვლები  

## მიზანი

FitPlanner-ს დაამატე **მომხმარებლის ანგარიშის რეგისტრაციის** შესაძლებლობა **ASP.NET Core Identity**-ის გამოყენებით. მომხმარებელს უნდა შეეძლოს ელფოსტისა და პაროლის მითითებით ანგარიშის შექმნა, ხოლო ინფორმაცია საიმედოდ უნდა ინახებოდეს SQL Server-ში.

ამ დავალებაში მთავარი მიზანია გაიგო, **როგორ მუშაობს მომხმარებლის Identity, პაროლის დაცული შენახვა და რეგისტრაციის პროცესის ვალიდაცია**.

> **ამ Ticket-ში არ ვაკეთებთ Login-ს, JWT Token-ის გენერაციას, Role-ებს, `[Authorize]`-ს ან Profile-ებზე წვდომის შეზღუდვას.** ეს საკითხები მომდევნო დავალებებში იქნება. მიმდინარე Profile CRUD ჯერ კიდევ მხოლოდ ლოკალური სასწავლო გარემოსთვისაა განკუთვნილი არ განათავსო საჯაროდ, სანამ Authorization არ დაემატება.

## ბიზნესკონტექსტი

აქამდე FitPlanner ინახავდა ადამიანის ფიზიკურ მონაცემებს `UserProfile` Entity-ში, მაგრამ არ ჰქონდა მომხმარებლის **ანგარიშის** ცნება.

ახალ ეტაპზე ერთმანეთისგან განვასხვავებთ:

- **Account / Identity User** — ავტორიზაციისთვის საჭირო მონაცემები, მაგალითად Email, Username და Password Hash;
- **UserProfile** — ფიზიკური მონაცემები, როგორიცაა Height, Weight, DateOfBirth და ActivityLevel.

**ჯერ არ არის საჭირო Account-ის დაკავშირება UserProfile-სთან.** ეს გაკეთდება ცალკე დავალებაში, როცა უკვე შესაძლებელი იქნება შესული მომხმარებლის იდენტიფიცირება.

## დავალება

### ნაწილი A — Identity-ის გამართვა

1. შეისწავლე, რა არის **Authentication**, რა არის **Authorization** და რით განსხვავდებიან ისინი.
2. გაარკვიე, რას გვაძლევს **ASP.NET Core Identity** და რატომ არ უნდა დავწეროთ პაროლების შენახვის მექანიზმი საკუთარი ხელით.
3. არსებულ პროექტს დაუმატე საჭირო **ASP.NET Core Identity / Entity Framework Core** კომპონენტები. პაკეტების ვერსიები შეათანხმე პროექტის `.NET` და `EF Core` ვერსიებთან.
4. შექმენი Identity მომხმარებლის მოდელი, მაგალითად `ApplicationUser`, რომელიც ეფუძნება Identity-ის შესაბამის User ტიპს.
5. Identity მონაცემებისთვის გამოიყენე **იგივე SQL Server ბაზა**, რომელსაც FitPlanner უკვე იყენებს.
6. არსებული `FitPlannerDbContext` სათანადოდ გააფართოვე Identity-ის მხარდასაჭერად ისე, რომ **`UserProfiles` ცხრილი და არსებული CRUD არ დაიკარგოს**. თუ იყენებ Custom Identity User-ს, განსაზღვრე Identity-ის Key ტიპი თანმიმდევრულად მთელ კონფიგურაციაში.
7. დაარეგისტრირე Identity-ის საჭირო სერვისები Dependency Injection-ში.
8. შექმენი ახალი Migration და გამოიყენე ბაზაზე. გადაამოწმე, რომ შეიქმნა Identity-ის შესაბამისი ცხრილები, მაგალითად `AspNetUsers` და სხვა საჭირო ცხრილები.

**მნიშვნელოვანი შეზღუდვა:** ახალმა Migration-მა არ უნდა წაშალოს `UserProfiles` ცხრილი ან მისი მონაცემები. Migration-ის გამოყენებამდე გადაამოწმე, რას აკეთებს მისი `Up()` მეთოდი.

### ნაწილი B — Registration Endpoint

შექმენი Request DTO (მაგალითად, `RegisterRequest`) და Endpoint:

```http
POST /api/auth/register
Content-Type: application/json
```

**Request-ის მაგალითი:**

```json
{
  "email": "intern@example.com",
  "password": "TrainingPass123!",
  "confirmPassword": "TrainingPass123!"
}
```

**მოთხოვნები:**

- ელფოსტა სავალდებულოა და უნდა ჰქონდეს სწორი ფორმატი;
- პაროლი სავალდებულოა და უნდა აკმაყოფილებდეს Identity-ში გამართულ Password Policy-ს;
- `confirmPassword` უნდა ემთხვეოდეს `password`-ს;
- ერთი და იმავე ელფოსტით მეორე ანგარიში **არ უნდა შეიქმნას**; ჩართე Identity-ის Unique Email-ის შესაბამისი წესი;
- ამ სასწავლო პროექტში **Username-ად გამოიყენე Email**, რათა Identity-ის Username-ის უნიკალურობაც მოქმედებდეს;
- მომხმარებლის ანგარიშის შექმნისთვის გამოიყენე Identity-ის შესაბამისი სერვისი, მაგალითად `UserManager<TUser>`;
- პაროლი **არ შეინახო ცალკე ველში**, არ დააბრუნო Response-ში და არ გამოიტანო ლოგებში;
- რეგისტრაციის წარმატებით დასრულებისას დააბრუნე `201 Created` და უსაფრთხო Response DTO, რომელიც შეიცავს მხოლოდ ახალი ანგარიშის `id`-სა და `email`-ს;
- **არ** დააბრუნო JWT, Cookie ან სხვა Login-ის შედეგი — ჯერ მხოლოდ რეგისტრაცია გვაქვს.

**წარმატებული Response-ის მაგალითი (`201 Created`):**

```json
{
  "id": "a7c5fef0-53ad-48a6-9e32-0a4fb4ff5a10",
  "email": "intern@example.com"
}
```

> `id` მხოლოდ მაგალითია. მისი რეალური ტიპი დამოკიდებულია Identity-ის შენ მიერ შერჩეულ Key ტიპზე. თუ `Guid`-ს აირჩევ, მაგალითის მსგავსი ფორმა ექნება.

### ნაწილი C — შეცდომების დამუშავება

API-მ უნდა გამოარჩიოს წარმატებული და წარუმატებელი შემთხვევები:

- არავალიდური Request — `400 Bad Request`;
- პაროლებისა და `confirmPassword`-ის შეუსაბამობა — `400 Bad Request`;
- Password Policy-ის დარღვევა — `400 Bad Request` და გასაგები ვალიდაციის შეტყობინება;
- უკვე რეგისტრირებული Email — `409 Conflict`;
- წარმატებული რეგისტრაცია — `201 Created`.

შეცდომები დააბრუნე **თანმიმდევრული JSON ფორმატით** (მაგალითად, `ValidationProblemDetails` ან საკუთარი, შეთანხმებული Error DTO). ჩვეულებრივი არავალიდური Request-ის გამო გაუთვალისწინებელი `500` არ უნდა მივიღოთ.

> უნიკალური Email-ის შემოწმება მხოლოდ წინასწარი `FindByEmailAsync()`-ით არ დაასრულო. საბოლოო შედეგიც გადაამოწმე Identity-ის `CreateAsync()`-ის შემდეგ. განმეორებითი ანგარიშის თავიდან აცილება მონაცემთა ბაზის უნიკალურობის შეზღუდვითაც უნდა იყოს გამყარებული (ამ ამოცანაში Email გამოიყენება Username-ად; შეამოწმე Identity-ის უნიკალური Username ინდექსი). განხილვისას ახსენი, რატომ არის ეს მნიშვნელოვანი ერთდროული Request-ებისთვის.

### ნაწილი D — ინტეგრაცია არსებულ API-სთან

1. გადაამოწმე, რომ ძველი Endpoint-ები ისევ მუშაობს:
   - `POST /api/profiles`
   - `GET /api/profiles/{id}`
   - `PUT /api/profiles/{id}`
   - `DELETE /api/profiles/{id}`
2. დარწმუნდი, რომ ახალი Identity ცხრილები **არ ანაცვლებს** `UserProfiles`-ს.
3. მონაცემთა ბაზაში გადაამოწმე რეგისტრირებული Account-ის ჩანაწერი. პაროლი არ უნდა ინახებოდეს Plain Text სახით; უნდა ინახებოდეს Identity-ის მიერ შექმნილი **Password Hash**.
4. პროექტის კონფიგურაციაში არ განათავსო რეალური პაროლები, Secret-ები ან Database Credentials საჯარო Repository-ში.
5. განაახლე `README.md`: აღწერე ახალი Endpoint, ლოკალური გამართვა და Migration-ის გამოყენება.

## შემოწმების სცენარები

Swagger-ით ან Postman-ით შეასრულე ყველა შემთხვევა:

| # | სცენარი | მოსალოდნელი შედეგი |
|---|---|---|
| 1 | სწორი Email, Password და ConfirmPassword | `201 Created`; შეიქმნა Account |
| 2 | იმავე Email-ით განმეორებითი რეგისტრაცია | `409 Conflict`; მეორე Account არ შეიქმნა |
| 3 | ცარიელი Email | `400 Bad Request` |
| 4 | არასწორი ფორმატის Email | `400 Bad Request` |
| 5 | ცარიელი Password | `400 Bad Request` |
| 6 | Password ვერ აკმაყოფილებს Password Policy-ს | `400 Bad Request` |
| 7 | Password და ConfirmPassword არ ემთხვევა | `400 Bad Request` |
| 8 | სწორი რეგისტრაციის შემდეგ ბაზის გადამოწმება | Account არსებობს; Plain Text Password არ ინახება |
| 9 | რეგისტრაციის შემდეგ ძველი Profile CRUD-ის შემოწმება | არსებული ფუნქციონალი მუშაობს |

**შენიშვნა:** ტესტირებისას გამოიყენე მხოლოდ გამოგონილი მონაცემები და საცდელი პაროლები.


---

**შემდეგი Ticket:** **FIT-006 — Login & JWT Authentication**. გაიცემა მხოლოდ FIT-005-ის Code Review-ის შემდეგ.

## სასწავლო წყაროები

- [ASP.NET Core Identity-ის მიმოხილვა (Microsoft Learn)](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/identity?view=aspnetcore-10.0)
- [Identity-ის მონაცემთა მოდელის მორგება (Microsoft Learn)](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/customize-identity-model?view=aspnetcore-10.0)
- [UserManager.CreateAsync მეთოდი (Microsoft Learn)](https://learn.microsoft.com/en-us/dotnet/api/microsoft.aspnetcore.identity.usermanager-1.createasync?view=aspnetcore-10.0)
