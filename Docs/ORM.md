# ActiveGear – שכבת ה-ORM

ה-ORM (Object-Relational Mapping) מחבר בין טבלאות מסד הנתונים (Access) לבין המודלים ב-C#.
השכבות שמעליו (Web API ואפליקציית ה-WPF) לא כותבות SQL בעצמן. הן קוראות לפעולות של הרפוזיטוריז ומקבלות בחזרה מודלים.

ה-ORM בנוי משלושה חלקים:

| # | חלק | תיקייה | תפקיד |
|---|---|---|---|
| 1 | מחלקה לעבודה עם DB | `ORM/DataAccess` | חיבור, פרמטרים, הרצת שאילתות, טרנזקציות |
| 2 | מפעל המודלים | `ORM/ModelsFactory` | הופך שורה מה-DB לאובייקט מודל |
| 3 | ניהול הגישה לנתונים | `ORM/Repositories` | שאילתה לכל Use Case + Unit of Work |

## תרשים המבנה

```
   Web API Controllers / WPF ViewModels
                   │
                   ▼
┌──────────────────────────────────────────────┐
│ 3. RepositoryUOW  (Unit of Work)             │
│    UsersRepository      CategoriesRepository │
│    ProductsRepository   CartItemsRepository  │
│    OrdersRepository     OrderItemsRepository │
│    OrderStatusRepository                     │
└───────────┬──────────────────────┬───────────┘
            │ SQL + פרמטרים        │ IDataReader
            ▼                      ▼
┌──────────────────────┐  ┌───────────────────────────┐
│ 1. IDbContext        │  │ 2. ModelsFactory          │
│    OledbContext      │  │    ICreator<T>            │
│                      │  │    UsersCreator, ...      │
└───────────┬──────────┘  └───────────────────────────┘
            ▼
   App_Data/ido_gav_project.accdb
```

---

## 1. מחלקה לעבודה עם DB – `ORM/DataAccess`

| קובץ | תיאור |
|---|---|
| `IDbContext.cs` | ממשק: `OpenConnection`, `CloseConnection`, `AddParameter`, `Select`, `SelectScalar`, `Insert`, `Update`, `Delete`, `GetLastInsertId`, `BeginTransaction`, `Commit`, `Rollback` |
| `OledbContext.cs` | המימוש עבור Access (`OleDbConnection`) |

- **חיבור אחד:** כל `OledbContext` מחזיק חיבור אחד, שנפתח פעם אחת ונסגר ב-`Dispose`.
- **פרמטרים:** קוראים ל-`AddParameter` לפני כל שאילתה. אחרי ההרצה הרשימה מתרוקנת. ב-OleDb הפרמטרים נקשרים **לפי הסדר** ולא לפי השם, ולכן מוסיפים אותם באותו סדר שבו הם מופיעים ב-SQL. שימוש בפרמטרים (ולא בשרשור מחרוזות) מגן מפני **SQL Injection**.
- **מזהה חדש:** `GetLastInsertId` מריץ `SELECT @@IDENTITY` על אותו חיבור ומחזיר את ה-AutoNumber של השורה שנוספה.
- **טרנזקציה:** כל פקודה שרצה בזמן טרנזקציה פתוחה משתייכת אליה. אם קוראים ל-`Dispose` לפני `Commit`, מתבצע `Rollback`.
- **מיקום הקובץ:** אם לא קראו ל-`OledbContext.SetDatabasePath(...)`, המחלקה מחפשת את `App_Data\ido_gav_project.accdb` בתיקיית ההרצה ובתיקיות שמעליה.

## 2. מפעל המודלים – `ORM/ModelsFactory`

| קובץ | תיאור |
|---|---|
| `ICreator.cs` | ממשק `ICreator<T>` עם פעולה אחת: `T CreateModel(IDataReader dataReader)` |
| `UsersCreator.cs`, `CategoriesCreator.cs`, `ProductsCreator.cs`, `CartItemCreator.cs`, `OrdersCreator.cs`, `OrderItemsCreator.cs`, `OrderStatusCreator.cs` | Creator לכל מודל |
| `ModelsFactory.cs` | מחזיק את כל ה-Creators. כל Creator נוצר בפעם הראשונה שמבקשים אותו (Lazy) |
| `DataReaderExtensions.cs` | `GetIntValue`, `GetStringValue`, `GetDecimalValue`, `GetBoolValue`, `GetDateValue`, `HasColumn`. הפעולות מטפלות ב-`NULL` ובעמודות שלא נבחרו בשאילתה |

- **מקום אחד להמרה:** כל מודל נבנה מהמסד במקום אחד בלבד. אם עמודה משתנה, מתקנים רק את ה-Creator שלה.
- **`CartItemCreator`:** אם השאילתה עשתה JOIN עם `Products`, הוא ממלא גם את `CartItem.Product`. בזכות זה מסך העגלה מקבל בבת אחת את השורה ואת פרטי המוצר.

## 3. ניהול הגישה לנתונים – `ORM/Repositories`

| קובץ | תיאור |
|---|---|
| `IRepository.cs` | ממשק CRUD: `Create`, `Update`, `Delete`, `GetById`, `GetAll` |
| `Repository.cs` | מחלקת בסיס: מחזיקה `IDbContext` ו-`ModelsFactory`, ופעולות עזר `ReadList`, `ReadSingle`, `ReadInt`, `ReadDecimal` |
| `UsersRepository.cs` | הרשמה, התחברות, פרופיל, התחברות מנהל |
| `CategoriesRepository.cs` | ניהול קטגוריות |
| `ProductsRepository.cs` | קטלוג, פרטי מוצר, ניהול מוצרים, מלאי |
| `CartItemsRepository.cs` | עגלת קניות |
| `OrdersRepository.cs` | הזמנות, דשבורד, תור FIFO |
| `OrderItemsRepository.cs` | פריטי הזמנה. המפתח מורכב, ולכן המחלקה לא מממשת `IRepository` |
| `OrderStatusRepository.cs` | טבלת סטטוסים (קריאה בלבד) |
| `RepositoryUOW.cs` | **Unit of Work**: נקודת הכניסה לכל הרפוזיטוריז ופעולות שנוגעות בכמה טבלאות |

- **`Create`:** מחזירה `bool`, וכותבת את המזהה החדש לתוך המודל (למשל `product.productId`).
- **`RepositoryUOW`:** יוצר `OledbContext` אחד ו-`ModelsFactory` אחד, וכל הרפוזיטוריז משתפים אותם. בזכות זה פעולה שנוגעת בכמה טבלאות יכולה לרוץ בטרנזקציה אחת:
  - `AddToCart` – בודקת מלאי ומאחדת שורות של אותו מוצר.
  - `PlaceOrder` – בודקת מלאי, יוצרת הזמנה, מעתיקה את העגלה ל-`OrderItems`, מורידה מלאי ומרוקנת את העגלה. אם שלב נכשל, שום דבר לא נשמר.
  - `CancelOrder` – מסמנת את ההזמנה כמבוטלת ומחזירה את הכמויות למלאי.
- **השאילתות:** כל פעולה מסומנת במספר ה-Use Case שלה מתוך [SQL_UseCases.md](SQL_UseCases.md).

---

## דוגמאות שימוש

**Web API – מסך קטלוג (1):**
```csharp
[HttpGet("catalog")]
public ProductCatalogViewModel GetCatalog(int? categoryId)
{
    using RepositoryUOW uow = new RepositoryUOW();
    return new ProductCatalogViewModel
    {
        Products = categoryId == null ? uow.ProductsRepository.GetAll()
                                      : uow.ProductsRepository.GetByCategory(categoryId.Value),
        Categories = uow.CategoriesRepository.GetAll()
    };
}
```

**Web API – תשלום (7):**
```csharp
[HttpPost("checkout")]
public IActionResult Checkout(int userId, string shippingAddress)
{
    using RepositoryUOW uow = new RepositoryUOW();
    int orderId = uow.PlaceOrder(userId, shippingAddress, out string error);
    if (orderId == 0)
        return BadRequest(error);
    return Ok(orderId);
}
```

**WPF – התראה על הזמנות חדשות ברקע (11.5):**
```csharp
List<Orders> newOrders = await Task.Run(() =>
{
    using RepositoryUOW uow = new RepositoryUOW();
    return uow.OrdersRepository.GetNewOrders(lastSeenOrderId);
});
```

> `RepositoryUOW` מחזיק חיבור פתוח, ולכן תמיד יוצרים אותו עם `using`: אחד לכל בקשה ב-Web API, ואחד לכל פעולה ב-WPF.
