# FIT-006 — Login & JWT Authentication

**პროექტი:** FitPlanner API  
**კვირა:** 3  
**ეტაპი:** 3.2 — Authentication  


## 1. მიზანი

წინა დავალებაში მომხმარებელს შეეძლო **ანგარიშის რეგისტრაცია**. ახლა დაამატე **შესვლის (Login)** მექანიზმი და **JWT Bearer Authentication**, რათა API-მ შეძლოს დადგენა, ვინ აგზავნის მოთხოვნას.

ამ დავალების ბოლოს მომხმარებელს უნდა შეეძლოს:

1. რეგისტრირებული Email-ითა და Password-ით შესვლა;
2. წარმატებული Login-ის შემდეგ შეზღუდული მოქმედების ვადის მქონე JWT Access Token-ის მიღება;
3. მიღებული Token-ის გამოყენება დაცული Endpoint-ის გამოსაძახებლად;
4. საკუთარ ანგარიშთან დაკავშირებული საბაზისო ინფორმაციის მიღება.

> **სასწავლო შეზღუდვა:** ამ Ticket-ში JWT-ს თავად გასცემ სასწავლო მიზნისთვის, მხოლოდ ლოკალურ სატესტო გარემოში. ასეთი თვითნაკეთი Token Issuer **არ უნდა გამოიყენო Production-ში** დამატებითი უსაფრთხოების არქიტექტურის გარეშე. რეალურ პროექტში უპირატესობა ენიჭება სტანდარტებზე დაფუძნებულ სანდო Identity/Authorization Provider-ს.

## 2. რა უნდა იცოდე დაწყებამდე

გამოიკვლიე და გაიგე შემდეგი ტერმინები:

- **Authentication** და **Authorization** — განსხვავება;
- **JWT (JSON Web Token)** — Header, Payload, Signature;
- **Claim** — რა ინფორმაცია შეიძლება იყოს Token-ში;
- **Bearer Token** — როგორ იგზავნება HTTP Request-ში;
- **401 Unauthorized** და **403 Forbidden** — განსხვავება;
- **Token Expiration** — რატომ უნდა ჰქონდეს Access Token-ს ვადა;
- **Signing Key** — რატომ არ შეიძლება მისი კოდში ან საჯარო Repository-ში შენახვა.

**შენიშვნა:** JWT-ის Payload ჩვეულებრივ *დაშიფრული არ არის* — მხოლოდ Base64Url-ითაა კოდირებული. Token-ში არ უნდა ჩადო პაროლი, Password Hash ან ჯანმრთელობის მონაცემები.

## 3. ფუნქციონალური მოთხოვნები

### ნაწილი A — Login Endpoint

შექმენი Endpoint:

```http
POST /api/auth/login
Content-Type: application/json
```

**Request-ის მაგალითი:**

```json
{
  "email": "intern@example.com",
  "password": "TrainingPass123!"
}
```

**მოთხოვნები:**

1. გამოიყენე ცალკე `LoginRequest` DTO.
2. Email და Password სავალდებულოა; არავალიდური ფორმატი ან ცარიელი მონაცემები სათანადოდ უნდა დამუშავდეს.
3. მომხმარებელი მოძებნე უკვე არსებულ **ASP.NET Core Identity** მომხმარებლებს შორის (`ApplicationUser`).
4. პაროლი გადაამოწმე **Identity-ის მექანიზმით** (მაგალითად, `SignInManager.CheckPasswordSignInAsync()`-ით ან `UserManager.CheckPasswordAsync()`-ით); არ შეადარო ჩვეულებრივი ტექსტი `PasswordHash`-ს.
5. გაითვალისწინე, რომ `CheckPasswordAsync()` **თავად არ უზრუნველყოფს Lockout-ს**. თუ აირჩევ ამ მიდგომას, აღწერე ეს შეზღუდვა README-ში; Lockout/Rate Limiting ცალკე დამატებით ნაწილშია.
6. არარსებული Email-ისა და არასწორი Password-ის შემთხვევაში დააბრუნე **ერთნაირი ზოგადი შეცდომა** — არ გაამჟღავნო, რომელი Email არსებობს ბაზაში.
7. თუ მომხმარებელი წარმატებით გადამოწმდა, დააგენერირე JWT Access Token.
8. Login-ის წარმატებისას დააბრუნე `200 OK`.
9. არასდროს დააბრუნო Password, PasswordHash, Signing Key ან სხვა საიდუმლო მონაცემი.

**წარმატებული Response-ის ფორმა:**

```json
{
  "accessToken": "<generated-jwt>",
  "tokenType": "Bearer",
  "expiresAtUtc": "2026-12-03T11:30:00Z"
}
```

> თარიღი მხოლოდ მაგალითია. რეალური `expiresAtUtc` დინამიკურად უნდა გამოითვალოს UTC დროით.

### ნაწილი B — JWT-ის შექმნა

Token-ში უნდა იყოს:

- **მომხმარებლის უნიკალური Id** (`sub` ან სათანადოდ შეთანხმებული Identifier Claim), Identity-ში გამოყენებული Key ტიპის გათვალისწინებით;
- **Issuer** (`iss`);
- **Audience** (`aud`);
- **Issued At** (`iat`) და **Expiration** (`exp`);
- სურვილისამებრ Email Claim (პაროლის ან ჯანმრთელობის ინფორმაციის გარეშე).

**მოთხოვნები:**

1. გამოიყენე ხელმოწერილი JWT (ამ სასწავლო პროექტში — ძლიერი შემთხვევითი საიდუმლოთი, HMAC SHA-256 ან სხვა სწორად გამართული მხარდაჭერილი ალგორითმით).
2. Access Token-ის მოქმედების ვადა განსაზღვრე **30 წუთით**.
3. ყველა დრო უნდა გამოიყენებდეს **UTC**-ს.
4. `Issuer`, `Audience` და `ExpirationMinutes` განათავსე კონფიგურაციაში.
5. **Signing Secret** შეინახე ლოკალურ User Secrets-ში ან Environment Variable-ში; **არ შეიტანო Git-ში** და არ ჩაწერო README-ში მისი რეალური მნიშვნელობა.
6. Token-ის გაცემის ლოგიკა არ უნდა იყოს მთლიანად Controller-ში თავმოყრილი; გამოიყენე ცალკე სერვისი/ინტერფეისი, მაგალითად `ITokenService`.
7. Token-ის ხელმოწერისთვის გამოყენებული Key საკმარისად ძლიერი უნდა იყოს; თუ კონფიგურაციაში Key აკლია ან არასწორია, აპლიკაციამ გამართვის ეტაპზევე უნდა გამოავლინოს პრობლემა.

### ნაწილი C — JWT Bearer Authentication-ის გამართვა

`Program.cs`-ში (ან შესაბამის კონფიგურაციის კლასში) დაამატე JWT Bearer Authentication.

**Token-ის ვალიდაციისას აუცილებელია:**

- ხელმოწერისა და Signing Key-ის შემოწმება;
- **Issuer**-ის შემოწმება;
- **Audience**-ის შემოწმება;
- **Expiration/Lifetime**-ის შემოწმება (Clock Skew იყოს გამოკვეთილად განსაზღვრული და მცირე);
- მხოლოდ დაშვებული ხელმოწერის ალგორითმების მიღება;
- არავალიდური ან ვადაგასული Token-ის უარყოფა.

გაარკვიე, როგორ მუშაობს `AddAuthentication()`, `AddJwtBearer()`, `UseAuthentication()` და `UseAuthorization()` და რა მნიშვნელობა აქვს Middleware-ების თანმიმდევრობას.

**დაცული Endpoint-ის გამოსაძახებელი Header-ის მაგალითი:**

```http
Authorization: Bearer <access-token>
```

### ნაწილი D — დაცული Endpoint

შექმენი:

```http
GET /api/auth/me
Authorization: Bearer <access-token>
```

**მოთხოვნები:**

1. Endpoint დაცული იყოს `[Authorize]`-ით და მუშაობდეს **JWT Bearer** Authentication-ით.
2. მომხმარებლის Id მოიპოვე **ვალიდირებული Token-ის Claim-ებიდან** და არა Request Body-დან ან თვითნებურად მიწოდებული UserId-დან.
3. დააბრუნე მხოლოდ უსაფრთხო ანგარიშის ინფორმაცია, მაგალითად `id` და `email`.
4. Token-ის გარეშე ან არავალიდური Token-ით მიმართვისას დააბრუნე **401 Unauthorized**.
5. Token-ით მიმართვისას Response-ში დაბრუნებული Id უნდა შეესაბამებოდეს Token-ში მითითებულ მომხმარებელს.

**წარმატებული Response-ის მაგალითი:**

```json
{
  "id": "a7c5fef0-53ad-48a6-9e32-0a4fb4ff5a10",
  "email": "intern@example.com"
}
```

> Id მხოლოდ მაგალითია; Identity-ის Key შეიძლება იყოს `string` ან `Guid`, იმის მიხედვით, როგორ ააწყვე FIT-005.

## 4. შეცდომების დამუშავება

| სცენარი | მოსალოდნელი HTTP Status |
|---|---|
| სწორი Email + Password | `200 OK` + Access Token |
| ცარიელი/არასწორი ფორმატის Request | `400 Bad Request` |
| არარსებული Email ან არასწორი Password | `401 Unauthorized` (ერთნაირი ზოგადი პასუხი) |
| `GET /api/auth/me` — Token-ის გარეშე | `401 Unauthorized` |
| `GET /api/auth/me` — არავალიდური ხელმოწერა | `401 Unauthorized` |
| `GET /api/auth/me` — ვადაგასული Token | `401 Unauthorized` |
| `GET /api/auth/me` — სწორი Token | `200 OK` |

**განსხვავება:** `403 Forbidden` გამოიყენება მაშინ, როდესაც მომხმარებელი ავტენტიკირებულია, მაგრამ კონკრეტულ მოქმედებაზე უფლება არ აქვს. ამ Ticket-ში Role/Permission შემოწმება **არ კეთდება**.

## 5. ტესტირების სცენარები

შეამოწმე Swagger-ით ან Postman-ით:

- [x] FIT-005-ით შექმნილი მომხმარებელი წარმატებით შედის სისტემაში.
- [x] სწორი Login აბრუნებს JWT-სა და `expiresAtUtc`-ს.
- [x] Login-ის Response-ში Password ან PasswordHash არ ჩანს.
- [x] არასწორი Password-ით Login აბრუნებს `401`-ს.
- [x] არარსებული Email-ით Login აბრუნებს `401`-ს, იგივე ზოგადი შეტყობინებით.
- [x] ცარიელი Email ან Password აბრუნებს `400`-ს.
- [x] `GET /api/auth/me` მუშაობს სწორი Bearer Token-ით.
- [x] `GET /api/auth/me` Token-ის გარეშე აბრუნებს `401`-ს.
- [x] დაზიანებული/შეცვლილი Token აბრუნებს `401`-ს.
- [x] სხვა Signing Key-ით ხელმოწერილი Token არ მიიღება.
- [x] ვადაგასული Token არ მიიღება (ტესტისთვის დროებით მცირე Expiration გამოიყენე **მხოლოდ ლოკალურ გარემოში**).
- [x] არასწორი Issuer ან Audience-ის მქონე Token არ მიიღება.
- [x] არსებული Registration Endpoint ისევ მუშაობს.
- [x] არსებული Profile CRUD არ გაფუჭებულა.

**ტესტირების წესი:** გამოიყენე მხოლოდ სატესტო მონაცემები. არ გამოაქვეყნო რეალური Token Screenshots-ში, Logs-ში ან Pull Request-ში.

## 6. Acceptance Criteria

- [x] `POST /api/auth/login` შექმნილია და გამართულად მუშაობს.
- [x] Login იყენებს ASP.NET Core Identity-ის მომხმარებლებს და პაროლის გადამოწმების მექანიზმს.
- [x] წარმატებულ Login-ზე ბრუნდება ხელმოწერილი JWT Access Token.
- [x] Token შეიცავს მომხმარებლის უნიკალურ Id-ს, Issuer-ს, Audience-სა და Expiration-ს.
- [x] Token-ის მოქმედების ვადა არის 30 წუთი.
- [x] JWT Secret **არ არის** Git-ში, Commit-ში, README-ში ან ჩვეულებრივ ლოგში.
- [x] კონფიგურირებულია JWT Bearer Authentication და Token Validation.
- [x] `GET /api/auth/me` დაცულია `[Authorize]`-ით.
- [x] არარსებული/არასწორი Credentials და არავალიდური Token სწორად მუშავდება.
- [x] Login Response არ ამჟღავნებს ანგარიშის არსებობას და არ შეიცავს საიდუმლო მონაცემებს.
- [x] JWT-ის გენერაციის ლოგიკა გამოყოფილია Controller-ისგან.
- [x] ყველა ტესტირების სცენარი შესრულებულია.
- [x] README განახლებულია Endpoint-ებით, არაგასაიდუმლო კონფიგურაციის ინსტრუქციით და უსაფრთხოების შეზღუდვებით.
- [ ] ცვლილებები ატვირთულია ცალკე Branch-ში; მომზადებულია Pull Request ან შეთანხმებული Commit-ები.

## 7. ამ Ticket-ში **არ შედის**

- Refresh Token და Token Rotation;
- Logout / Token Revocation / Blacklist;
- Role-ები და Permission-ები;
- Email Confirmation და Password Reset;
- `UserProfile`-ის `ApplicationUser`-თან დაკავშირება;
- არსებული `POST/GET/PUT/DELETE /api/profiles` Endpoint-ების დაცვა ან Ownership-ის შემოწმება;
- OAuth / OpenID Connect Provider-ის აშენება;
- Production Deployment.

> **უსაფრთხოება:** Profile CRUD ჯერ კიდევ დაუცველია; პროექტი დარჩეს მხოლოდ ლოკალურ/იზოლირებულ სასწავლო გარემოში. ამის საჯაროდ განთავსება ამ ეტაპზე არ შეიძლება.

## 8. დამატებითი (არასავალდებულო) გამოწვევა

თუ ძირითადი დავალება უპრობლემოდ შეასრულე:

1. შეისწავლე **Account Lockout** და **Login Rate Limiting**. ახსენი, რომელი თავდასხმებისგან გვეხმარებიან.
2. დაამატე მოკლე Unit Test-ები Token Service-ისთვის ან Integration Test-ები `401/200` სცენარებისთვის, თუ ტესტების საფუძვლები უკვე იცი.
3. Swagger/OpenAPI-ში გაამართე Bearer Authentication-ის გამოყენება, რათა `/me` დაცული Endpoint-ის ტესტირება იყოს მოსახერხებელი.




