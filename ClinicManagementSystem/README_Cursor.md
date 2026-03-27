# Clinic Management System (ASP.NET Core MVC + PostgreSQL)

Этот проект создан для курсовой работы и подключается к **существующей** PostgreSQL базе данных `Clinic`.

## 1) Предварительные требования

- .NET SDK установлен (у вас уже есть `net10.0` preview)
- PostgreSQL запущен локально и доступен по `localhost`
- База `Clinic` создана и содержит таблицы из ТЗ

## 2) Настройка connection string

Откройте `appsettings.json` и замените пароль:

- `ConnectionStrings:Clinic` → `Password=YOUR_PASSWORD`

Пример:

`Host=localhost;Database=Clinic;Username=postgres;Password=ваш_пароль`

## 3) Запуск проекта

Из папки проекта:

```powershell
cd C:\Users\Danil\source\repos\ClinicApp\ClinicManagementSystem
dotnet run
```

По умолчанию сидятся роли и создаётся админ:

- Email: `admin@clinic.local`
- Password: `Admin123!ChangeMe`

Меняется в `appsettings.json` → `Seed:*`.

## 4) Identity (таблицы авторизации)

В текущей версии Identity использует **свои** таблицы (`AspNetUsers`, `AspNetRoles`, ...), чтобы не конфликтовать с существующей таблицей `Users`.

Для создания миграций/таблиц Identity:

```powershell
dotnet tool install --local dotnet-ef --version 10.0.5
dotnet ef migrations add InitIdentity
dotnet ef database update
```

## 5) Scaffolding моделей из существующей БД (ВАЖНО)

Сейчас в `Models/Entities/*` лежат **упрощённые** сущности для старта UI.  
Для корректного соответствия схеме ваших таблиц нужно сделать scaffold из реальной БД:

```powershell
cd C:\Users\Danil\source\repos\ClinicApp\ClinicManagementSystem
dotnet tool restore

.\scripts\scaffold.ps1 -ConnectionString "Host=localhost;Database=Clinic;Username=postgres;Password=ВАШ_ПАРОЛЬ"
```

После scaffold:
- модели появятся в `Models/Entities/Scaffolded`
- контекст появится/обновится в `Models/Data/ScaffoldedClinicContext.cs`

Дальше вы можете:
- либо переключить проект на scaffolded context,
- либо перенести нужные конфигурации (ключи/связи) в текущий `ClinicContext`.

## 6) Роли и доступ

- **Admin**: видит всё, доступ к админке (`/Admin/Dashboard`, Patients CRUD, Audit Log)
- **Doctor/Nurse**: доступ к `/Doctor/Dashboard` и `api/appointments/mine` (только свои записи при наличии DoctorId)
- **Patient**: доступ к `/Patient/Dashboard` и `api/appointments/mine` (только свои записи при наличии PatientId)

## 7) Примечание про “16 таблиц”

В списке из ТЗ сейчас перечислено **15** таблиц (Patients, Doctors, Nurses, Departments, Appointments, Medical_Records, Patient_Diagnoses, Prescriptions, Medications, Suppliers, Test_Types, Lab_Tests, Billings, Users, Audit_Log).  
Если у вас действительно 16 — добавьте название 16-й таблицы, и я включу её в scaffold/контекст/CRUD.

