# ActiveGear – פלטפורמת מסחר וניהול מלאי

פרויקט גמר בהנדסת תוכנה (5 יח"ל) – שירותי אינטרנט, תכנות אסינכרוני ומסדי נתונים (883589).
ספר הפרויקט המלא נמצא בתיקייה `ProjectBook/`.

## מבנה המאגר

```
alex_project.sln            קובץ ה-Solution – פותחים אותו ב-Visual Studio
App_Data/                   מסד הנתונים (Access): ido_gav_project.accdb
alex_project/               Web API (ASP.NET Core)
LegoClassLibrary/           ספריית מחלקות: Models, ViewModels, Attributes, ORM
ProjectBook/                ספר הפרויקט (Word + PDF)
  ActiveGear_SQL_Part1_UseCases.docx       משפטי SQL לכל Use Case, עם אבות-טיפוס
  ActiveGear_SQL_Part2_Repositories.docx   משפטי SQL לכל פעולה ב-Repository
```

## מה צריך במחשב

- Windows (הגישה ל-Access דרך OleDb עובדת רק ב-Windows)
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) או Visual Studio 2022
- Microsoft Access Database Engine 2016 Redistributable (64-bit) – אם Microsoft Office (64-bit) מותקן, הרכיב כבר קיים

## הרצה

```
git clone <כתובת המאגר>
cd alex_project
dotnet build alex_project.sln
dotnet run --project alex_project
```

או: פותחים את `alex_project.sln` ב-Visual Studio ומריצים את הפרויקט `alex_project`.

הקוד מוצא את מסד הנתונים לבד (מחפש `App_Data\ido_gav_project.accdb` בתיקיות שמעל תיקיית ההרצה).
אפשר גם לקבוע נתיב ידנית: `OledbContext.SetDatabasePath(path)`.

> לפני הרצה יש לסגור את הקובץ ב-Access, אחרת הוא נעול.
