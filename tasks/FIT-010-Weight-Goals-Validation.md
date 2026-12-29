# FIT-010 — Weight Goals & Goal Validation

**პროექტი:** FitPlanner API  
**ეტაპი:** Week 6 / Ticket 10  
**სტატუსი:** In Review  
**წინაპირობა:** FIT-009 — FFMI & Body Composition დამტკიცებულია.

## 1. მიზანი

FitPlanner-ში მომხმარებელი უკვე ინახავს საკუთარ მონაცემებს და ითვლის BMI/FFMI-ს. ახლა მას უნდა შეეძლოს **წონის მიზნის** შექმნა:

1. `LoseWeight` — დაკლება;
2. `GainWeight` — მომატება;
3. `MaintainWeight` — შენარჩუნება.

მომხმარებელი მიუთითებს **სასურველ წონასა** და **საბოლოო თარიღს**. API-მ უნდა შეამოწმოს მონაცემები, გამოითვალოს კვირაში საჭირო საშუალო ცვლილება და მხოლოდ ვალიდური, დაბალი რისკის სასწავლო სცენარებისთვის შეინახოს აქტიური Goal.

> **მნიშვნელოვანი:** ეს არის პროგრამირების სავარჯიშო და არა სამედიცინო გადაწყვეტილების სისტემა. რამდენიმე ველით ვერ დავადგენთ, ადამიანისთვის კონკრეტული წონის ცვლილება უსაფრთხოა თუ არა. „შესაძლებელია/საჭიროა დამატებითი შეფასება“ მხოლოდ პროგრამის სასწავლო წესებს გამოხატავს და არა სამედიცინო ნებართვას.

## 2. შესასწავლი თემები

1. Enum-ები და Business Rules;
2. `DateOnly`, დროის გამოთვლები, UTC-ის შეთანხმებული გამოყენება;
3. Domain Validation vs Request Validation;
4. EF Core Relationship, Foreign Key და Migration;
5. მონაცემთა შეთანხმებულობა, Duplicate Active Goal და `409 Conflict`;
6. Unit Test-ები Date/Boundary Cases-ზე.

## 3. მონაცემთა მოდელი

შექმენი **WeightGoal** Entity. სავალდებულო ინფორმაცია:

| ველი | მნიშვნელობა |
|---|---|
| `Id` | Unique Identifier |
| `ApplicationUserId` | მიმდინარე მომხმარებლის Identity ID / Foreign Key |
| `GoalType` | `LoseWeight`, `GainWeight`, `MaintainWeight` |
| `StartWeightKg` | მიზნის შექმნისას პროფილში არსებული წონის **სნეპშოტი** |
| `TargetWeightKg` | სასურველი წონა |
| `CreatedAtUtc` | შექმნის თარიღი/დრო UTC-ში |
| `TargetDate` | საბოლოო თარიღი (`DateOnly`) |
| `Status` | მაგალითად `Active`, `Completed`, `Cancelled` |

- მიზანი ეკუთვნის **მომხმარებელს**, რომელსაც შეუძლია ჰქონდეს ძველი დასრულებული/გაუქმებული მიზნების ისტორიაც.
- ერთ მომხმარებელს უნდა ჰქონდეს **არაუმეტეს ერთი Active Goal**. უზრუნველყავი ეს არა მარტო C#-ში შემოწმებით, არამედ ბაზის დონეზეც (SQL Server-ის Filtered Unique Index ან ეკვივალენტური გადაწყვეტა).
- `StartWeightKg` შექმნის მომენტში სერვერმა თავად უნდა აიღოს `UserProfile`-დან; Request-ში **არ ენდო** მომხმარებლის მიერ გადაცემულ საწყის წონას ან UserId-ს.
- დაამატე Migration ისე, რომ არსებული `UserProfiles` და Identity ანგარიშები არ დაიკარგოს.

## 4. ბიზნესლოგიკა და ვალიდაცია

### A. საბაზისო ვალიდაციები

- მომხმარებელი უნდა იყოს ავტენტიკირებული და ჰქონდეს საკუთარი Profile.
- ამ სასწავლო Goal Generator-ით მხოლოდ **20 წლისა და უფროსი** მომხმარებლების მიზნები დამუშავდეს. ასაკი გამოითვალე `DateOfBirth`-დან. 20 წლამდე შემთხვევა დააბრუნე `422 Unprocessable Entity`-ით და შესაბამისი განმარტებით (არა ჯანმრთელობის შეფასებით).
- `TargetWeightKg` უნდა იყოს დადებითი.
- `TargetDate` უნდა იყოს **მომავალში**, არა დღევანდელი ან წარსული თარიღი.
- თარიღების შედარებისთვის გამოიყენე შეთანხმებული პოლიტიკა — **UTC calendar date**; სასურველია `TimeProvider` ან სხვა ტესტირებადი Clock abstraction.
- თუ `GoalType = LoseWeight`, `TargetWeightKg < StartWeightKg`.
- თუ `GoalType = GainWeight`, `TargetWeightKg > StartWeightKg`.
- თუ `GoalType = MaintainWeight`, მიზნობრივი წონა უნდა ემთხვეოდეს საწყის წონას (სასწავლო პოლიტიკით ტოლერანტობა მაქსიმუმ `0.1 კგ`).

### B. ცვლილების სიჩქარე

გამოითვალე:

```text
DurationDays = TargetDate - CurrentUtcDate
DurationWeeks = DurationDays / 7
AverageChangeKgPerWeek = Abs(TargetWeightKg - StartWeightKg) / DurationWeeks
```

გამოთვლა არ უნდა იწვევდეს ნულზე გაყოფას. გეგმის დასადგენად კვირების რაოდენობა შეიძლება ათწილადი რიცხვით გამოიყენო; **არ დაამრგვალო მთელ კვირებამდე**.

მაგალითი: `90 კგ → 82 კგ`, 8 კვირაში ⇒ საშუალოდ `1 კგ/კვირაში` დაკლება.

### C. დემონსტრაციული Risk Rules

ეს წესები გამოიყენე **როგორც სასწავლო Product Policy**, არა როგორც კლინიკურად საკმარისი უსაფრთხოების შეფასება:

- დაკლებისთვის თუ საშუალო ცვლილება **აღემატება 0.9 კგ/კვირას**, მიზანი მონიშნე `RequiresReview` შედეგად და **არ გაააქტიურო ავტომატურად**.
- მომატებისთვის თუ საშუალო ცვლილება **აღემატება 0.5 კგ/კვირას**, ასევე მონიშნე `RequiresReview`. ეს მაჩვენებელი მხოლოდ სასწავლო კონფიგურაციაა, არა უნივერსალური სამედიცინო ნორმა.
- თუ დაკლების მიზნის შედეგად გამოთვლილი საბოლოო BMI **18.5-ზე ნაკლები** გამოდის, `RequiresReview`; BMI მარტო არ არის უსაფრთხოების სრული შეფასება.
- შეუსაბამო GoalType / Weight / Date → `400 Bad Request`.
- `RequiresReview` სცენარზე დააბრუნე **`422 Unprocessable Entity`**, პრობლემის კოდი, გასაგები გაფრთხილება და გამოთვლილი მაჩვენებელი; **არ შექმნა Active Goal**.

> ზედა ზღვარზე დაბალი შედეგი **არ ნიშნავს**, რომ მიზანი გარანტირებულად უსაფრთხოა. არასოდეს დააბრუნო ტექსტი `MedicallyApproved` / `100% Safe`. მედიკამენტების, დაავადებების, ორსულობის, კვებითი დარღვევების და სხვა გარემოებების შეფასება არ არის ამ API-ის ფუნქცია. თუ ოდესმე რეალური სამომხმარებლო პროდუქტი გახდება, საჭიროა კლინიკური ექსპერტიზა.

წესების ზღვრული მნიშვნელობები განათავსე ერთ ცენტრალურ ადგილას (მაგალითად Config/Options ან Constants), არა მიმოფანტულ Controller-ებში.

## 5. Endpoint-ები

### A. მიზნის შექმნა

```http
POST /api/goals/me
Authorization: Bearer <access-token>
Content-Type: application/json
```

Request:

```json
{
  "goalType": "LoseWeight",
  "targetWeightKg": 82,
  "targetDate": "2027-03-01"
}
```

`targetDate` მაგალითია; ტესტირებისას გამოიყენე მომავალი თარიღი.

მოთხოვნები:

- `201 Created` — ვალიდური Goal შეიქმნა;
- `400 Bad Request` — არასწორი GoalType, მიზნობრივი წონა ან თარიღი;
- `401 Unauthorized` — Token არ არის ან არავალიდურია;
- `404 Not Found` — მომხმარებელს პროფილი არ აქვს;
- `409 Conflict` — მომხმარებელს უკვე აქვს Active Goal;
- `422 Unprocessable Entity` — ასაკობრივი შეზღუდვა ან `RequiresReview`.

წარმატებული Response-ის მაგალითი:

```json
{
  "id": "d68ac797-8f88-4b25-acee-a774f5c8c1a5",
  "goalType": "LoseWeight",
  "startWeightKg": 90,
  "targetWeightKg": 86,
  "targetDate": "2027-03-01",
  "averageChangeKgPerWeek": 0.41,
  "status": "Active",
  "note": "Educational estimate; not medical clearance."
}
```

ზემოთ მითითებული რიცხვები ილუსტრაციულია და ზუსტი საშუალო ცვლილება **რეალური შექმნის თარიღის მიხედვით** უნდა დაითვალოს, არა Response-ში მითითებული სტატიკური `0.41` მნიშვნელობის მიხედვით.

### B. აქტიური მიზნის ნახვა

```http
GET /api/goals/me
Authorization: Bearer <access-token>
```

- `200 OK` — მიმდინარე მომხმარებლის Active Goal;
- `404 Not Found` — აქტიური მიზანი არ არსებობს;
- `401 Unauthorized` — Token-ის არქონა/არასწორობა.

### C. აქტიური მიზნის გაუქმება

```http
DELETE /api/goals/me
Authorization: Bearer <access-token>
```

- ფაქტობრივი Hard Delete-ის ნაცვლად შეცვალე Goal-ის Status `Cancelled`-ზე, რომ ისტორია შენარჩუნდეს.
- წარმატებაზე `204 No Content`, არარსებული Active Goal-ზე `404 Not Found`.
- გაუქმების შემდეგ მომხმარებელს შეუძლია ახალი Active Goal შექმნას.

## 6. ტესტირების სცენარები

- [x] `LoseWeight`: 90 → 86 კგ, 10 კვირაში → ვალიდური სცენარი.
- [x] `GainWeight`: 70 → 73 კგ, 10 კვირაში → ვალიდური სცენარი.
- [x] `MaintainWeight`: მიმდინარე წონასთან ტოლი მიზანი და მომავალი თარიღი → ვალიდური სცენარი.
- [x] `LoseWeight`, მაგრამ TargetWeight მეტია მიმდინარე წონაზე → `400`.
- [x] `GainWeight`, მაგრამ TargetWeight ნაკლებია მიმდინარე წონაზე → `400`.
- [x] `TargetDate` დღეს ან წარსულში → `400`.
- [x] დაკლება 90 → 60 კგ, 2 კვირაში → `422 RequiresReview` და Goal არ აქტიურდება.
- [x] დაკლების შემდეგ მიზნობრივი BMI < 18.5 → `422 RequiresReview`.
- [x] 20 წლამდე ასაკი → `422`.
- [x] ერთი მომხმარებლის მეორე Active Goal → `409`.
- [x] User A-ს Goal არ ჩანს User B-ის მოთხოვნებში.
- [x] Cancel-ის შემდეგ ახალი Goal წარმატებით იქმნება.
- [x] Profile-ის წონის მოგვიანებით შეცვლა **არ ცვლის** ადრე შენახულ `StartWeightKg` სნეპშოტს.
- [x] მინიმუმ **8 Unit Test** Business Rules-ისთვის, მათ შორის თარიღის ზღვარი და რისკიანი შემთხვევები.

## 7. Acceptance Criteria

- [x] არსებობს WeightGoal Entity, GoalType/Status და Migration.
- [x] User → WeightGoals Relationship სწორია.
- [x] ერთ მომხმარებელზე მაქსიმუმ ერთი Active Goal გარანტირებულია ბაზის დონეზეც.
- [x] API იყენებს Token-დან მიღებულ მომხმარებლის ID-ს.
- [x] POST/GET/DELETE Endpoint-ები მუშაობს და აქვთ შეთანხმებული Status Code-ები.
- [x] Validation და Business Logic ცალკე Service-შია და Unit Test-ებით მოწმდება.
- [x] Risk Rules არ ამტკიცებს სამედიცინო უსაფრთხოებას და `RequiresReview` არ აქტიურდება.
- [x] Migration არ აზიანებს ძველ მონაცემებს.
- [x] README-ში დამატებულია Goal API-ის აღწერა და სასწავლო შეზღუდვები.
- [ ] ჩაბარებულია Pull Request და ტესტების შედეგები.

## 8. ამ Ticket-ში არ შედის

- TDEE / BMR / Daily Calorie Target;
- ცილა / ცხიმი / ნახშირწყლები;
- კვებების რაოდენობაზე განაწილება;
- სხეულის წონის ისტორიის ავტომატური ანალიზი;
- Goal-ის კლინიკური დამტკიცება.

### საცნობარო მასალა

- CDC — Steps for Losing Weight (ზოგადი კონტექსტი): https://www.cdc.gov/healthy-weight-growth/losing-weight/
- CDC — BMI is a screening measure: https://www.cdc.gov/bmi/about/
