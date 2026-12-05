# ActiveGear – שאילתות SQL לפי Use Case (מסך)

המסמך מפרט, לכל מסך במערכת (כל עמוד שמוביל לעמוד אחר), את:
- **ניווט** – מאיזה מסך מגיעים ולאן אפשר להמשיך.
- **זרימת DFD** – לאיזו זרימה בדיאגרמת DFD-0 הפעולה שייכת.
- **ViewModel** – איזה ViewModel מקבל את הנתונים.
- **אב טיפוס (פרוטוטיפ)** – חתימת הפעולה ב-C# (טענת כניסה / טענת יציאה).
- **שאילתת SQL** – כתובה בתחביר Microsoft Access (קובץ `ido_gav_project.accdb`).

**איפה זה בקוד:** כל השאילתות ממומשות ב-ORM של הפרויקט (תיקייה `ORM/`). מעל כל אב טיפוס מצוין באיזו מחלקה הוא נמצא. הסבר מלא על מבנה ה-ORM נמצא ב-[ORM.md](ORM.md).

| מחלקה | מסכים |
|---|---|
| `ProductsRepository` | 1, 2, 6.4, 7.6, 9.3, 11.1, 11.3, 12, 13, 15.6, 16 |
| `CategoriesRepository` | 1.2, 13.1, 14 |
| `UsersRepository` | 3, 4, 5, 10, 15.8 |
| `CartItemsRepository` | 6, 7.2, 7.7 |
| `OrdersRepository` | 7.3, 8.1, 9.1, 11.2, 11.4, 11.5, 15 |
| `OrderItemsRepository` | 7.5, 8.2, 9.2, 9.4, 15.3 |
| `OrderStatusRepository` | 15.4 |
| `RepositoryUOW` | פעולות שנוגעות בכמה טבלאות: 6.5 הוספה לעגלה, 7 ביצוע הזמנה, 15.6 ביטול הזמנה |

שימוש לדוגמה:
```csharp
using RepositoryUOW uow = new RepositoryUOW();
List<Products> list = uow.ProductsRepository.GetByCategory(2);
```

> **פרמטרים:** בשאילתות מופיעים פרמטרים בשם `@Name` כדי שיהיה ברור מה נכנס לכל מקום.
> ב-`OleDb` הפרמטרים נקשרים **לפי הסדר** שבו הם מופיעים בשאילתה (לא לפי השם), לכן יש להוסיף אותם ל-`OleDbCommand` באותו הסדר.

---

## 0. זרימות ה-DFD-0 (מקרא)

| קוד | כיוון | זרימה |
|---|---|---|
| **D1** | לקוח ← מערכת | בקשות חיפוש, הרשמה ורכישה |
| **D2** | מערכת ← לקוח | קטלוג, פרטי מוצר ואישור הזמנה |
| **D3** | מנהל ← מערכת | עדכון מוצרים, קטגוריות ומלאי |
| **D4** | מערכת ← מנהל | הזמנות נכנסות והתראות מלאי נמוך |

## 0.1 מפת הניווט בין המסכים

```
משתמש מזדמן / לקוח רשום (Web)
  [1] קטלוג מוצרים ─► [2] פרטי מוצר ─► (הוספה לעגלה) ─► [6] עגלה
        │                    │ אורח                         │
        │                    └─► [4] התחברות ◄─► [3] הרשמה   ▼
        ├─► [5] פרופיל אישי                           [7] תשלום (Checkout)
        └─► [9] היסטוריית הזמנות ─► [9.1] פרטי הזמנה      │
                         ▲                                  ▼
                         └──────────────────── [8] אישור הזמנה

מנהל מערכת (WPF)
  [10] התחברות מנהל ─► [11] דשבורד ─┬─► [12] ניהול מוצרים ─► [13] עורך מוצר (הוספה/עריכה)
                                    ├─► [14] ניהול קטגוריות
                                    ├─► [15] תור הזמנות (FIFO) ─► [15.1] טיפול בהזמנה
                                    └─► [16] התראות מלאי נמוך ─► [13] עורך מוצר
```

## 0.2 שינויים שבוצעו במסד הנתונים

השינויים הבאים **בוצעו** בקובץ `App_Data/ido_gav_project.accdb` (עותק של הקובץ המקורי נשמר ב-`App_Data/ido_gav_project_backup_before_schema_fix.accdb`):

| טבלה.עמודה | כרגע | צריך להיות | למה |
|---|---|---|---|
| `CartItem.UserId` | **לא היה קיים** | Number (Long) + קשר (FK) ל-`Users` | בלי זה כל הלקוחות חולקים עגלה אחת |
| `Users.Address` | **לא היה קיים** | Short Text (200) | ה-Use Case "עדכון כתובת למשלוח" |
| `Users.PasswordHash` | Number | Short Text (255) | גיבוב PBKDF2 הוא מחרוזת (Base64) |
| `Users.Phone` | Number | Short Text (10) | מספר כ-Number מאבד את ה-0 בהתחלה (`0501234567` → `501234567`); ה-0 הוחזר לכל המספרים בני 9 ספרות |
| `Users.IsAdmin` | Short Text | Yes/No | ערך בוליאני |
| `Orders.OrderDate` | Short Text | Date/Time | כדי למיין לפי FIFO ולפי תאריך |
| `Products.Price`, `Orders.TotalAmount`, `OrderItems.UnitPrice` | Number (Long) | Currency | מחיר עם אגורות (במודל זה `decimal`) |

במודלים נוספו בהתאם `CartItem.UserId` ו-`Users.Address`, ו-`OrderStatus.OrderStatusId` שונה ל-`int` (כמו במסד).

השאילתות להלן כתובות למבנה **אחרי** התיקון. שמות העמודות הם בדיוק השמות שבקובץ (כולל `productID`, `categoryId`, `StoceQuantity`).

---

# חלק א' – משתמש מזדמן (אורח)

## 1. מסך קטלוג מוצרים (דף הבית)
- **ניווט:** נקודת הכניסה לאתר ← פרטי מוצר / התחברות / הרשמה
- **DFD:** D1 (בקשת חיפוש וסינון) ← D2 (נתוני קטלוג)
- **ViewModel:** `ProductCatalogViewModel` (`Products`, `Categories`)

**1.1 הצגת רשימת המוצרים**
```csharp
// ProductsRepository
public List<Products> GetAll()
```
```sql
SELECT productID, categoryId, ProductName, Price, StoceQuantity, ImageUrl
FROM Products
ORDER BY ProductName;
```

> שם הקטגוריה של כל מוצר נלקח מרשימת `Categories` שב-ViewModel (שאילתה 1.2).

**1.2 שליפת הקטגוריות לתפריט הסינון**
```csharp
// CategoriesRepository
public List<Categories> GetAll()
```
```sql
SELECT CategoryId, CategoryName, Description
FROM Categories
ORDER BY CategoryName;
```

**1.3 סינון מוצרים לפי קטגוריה**
```csharp
// ProductsRepository
public List<Products> GetByCategory(int categoryId)
```
```sql
SELECT productID, categoryId, ProductName, Price, StoceQuantity, ImageUrl
FROM Products
WHERE categoryId = @CategoryId
ORDER BY ProductName;
```

**1.4 סינון מוצרים לפי טווח מחירים**
```csharp
// ProductsRepository
public List<Products> GetByPriceRange(decimal minPrice, decimal maxPrice)
```
```sql
SELECT productID, categoryId, ProductName, Price, StoceQuantity, ImageUrl
FROM Products
WHERE Price BETWEEN @MinPrice AND @MaxPrice
ORDER BY Price;
```

**1.5 סינון משולב – קטגוריה + טווח מחירים**
```csharp
// ProductsRepository
public List<Products> GetByCategoryAndPrice(int categoryId, decimal minPrice, decimal maxPrice)
```
```sql
SELECT productID, categoryId, ProductName, Price, StoceQuantity, ImageUrl
FROM Products
WHERE categoryId = @CategoryId
  AND Price BETWEEN @MinPrice AND @MaxPrice
ORDER BY Price;
```

**1.6 חיפוש מוצר לפי שם**
```csharp
// ProductsRepository
public List<Products> SearchByName(string text)
```
```sql
SELECT productID, categoryId, ProductName, Price, StoceQuantity, ImageUrl
FROM Products
WHERE ProductName LIKE '%' & @Text & '%'
ORDER BY ProductName;
```
> בעץ התהליכים מופיע "עץ חיפוש בינארי בזיכרון" – את העץ בונים ב-C# מהתוצאה של 1.1; השאילתה הזו היא החיפוש הישיר מול המסד.

**1.7 טווח המחירים הקיים (לגבולות של מסנן המחיר)**
```csharp
// ProductsRepository
public (decimal Min, decimal Max) GetPriceBounds()
```
```sql
SELECT MIN(Price) AS MinPrice, MAX(Price) AS MaxPrice
FROM Products;
```

## 2. מסך פרטי מוצר
- **ניווט:** מקטלוג (לחיצה על מוצר) ← עגלה (לקוח רשום) / התחברות (אורח) / חזרה לקטלוג
- **DFD:** D1 (בקשת מוצר) ← D2 (פרטי מוצר: מחיר, מלאי ותמונה)
- **ViewModel:** `ProductDetailsViewModel` (`Product`, `Category`)

**2.1 שליפת הפרטים המלאים של מוצר נבחר + הקטגוריה שלו**
```csharp
// ProductsRepository
public ProductDetailsViewModel? GetDetails(int productId)
```
```sql
SELECT p.productID, p.categoryId, p.ProductName, p.Price, p.StoceQuantity, p.ImageUrl,
       c.CategoryName, c.Description
FROM Products AS p INNER JOIN Categories AS c ON p.categoryId = c.CategoryId
WHERE p.productID = @ProductId;
```

**2.2 מוצרים נוספים מאותה קטגוריה (המשך ניווט)**
```csharp
// ProductsRepository
public List<Products> GetRelated(int categoryId, int productId)
```
```sql
SELECT TOP 4 productID, categoryId, ProductName, Price, StoceQuantity, ImageUrl
FROM Products
WHERE categoryId = @CategoryId
  AND productID <> @ProductId
  AND StoceQuantity > 0
ORDER BY productID DESC;
```

## 3. מסך הרשמה (Sign Up)
- **ניווט:** מקטלוג / מהתחברות ← התחברות (אחרי הרשמה מוצלחת)
- **DFD:** D1 (בקשת הרשמה)
- **ViewModel:** `RegisterViewModel` (מבוסס `Users`)

**3.1 בדיקה שהאימייל פנוי**
```csharp
// UsersRepository
public bool IsEmailExists(string email)
```
```sql
SELECT COUNT(*) FROM Users WHERE Email = @Email;
```

**3.2 בדיקה ששם המשתמש פנוי**
```csharp
// UsersRepository
public bool IsUserNameExists(string userName)
```
```sql
SELECT COUNT(*) FROM Users WHERE UserName = @UserName;
```

**3.3 הוספת משתמש חדש** (הסיסמה מגובבת ב-PBKDF2 ב-C# לפני השמירה – לא שומרים טקסט גלוי)
```csharp
// UsersRepository
public bool Create(Users model)   // אחרי ההוספה model.UserId מכיל את המזהה החדש
```
```sql
INSERT INTO Users (UserName, Email, PasswordHash, FullName, Phone, Address, IsAdmin)
VALUES (@UserName, @Email, @PasswordHash, @FullName, @Phone, @Address, False);
```
```sql
SELECT @@IDENTITY;
```

---

# חלק ב' – לקוח רשום

## 4. מסך התחברות (Login)
- **ניווט:** מקטלוג / מפרטי מוצר (ניסיון להוסיף לעגלה) / מהרשמה ← קטלוג (או חזרה לעמוד שממנו הגיע)
- **DFD:** D1 (פרטי הזדהות)
- **ViewModel:** `LoginViewModel`

**4.1 שליפת המשתמש לפי אימייל**
```csharp
// UsersRepository
public Users? GetByEmail(string email)
```
```sql
SELECT UserId, UserName, Email, PasswordHash, FullName, Phone, Address, IsAdmin
FROM Users
WHERE Email = @Email;
```
> **חשוב:** את הסיסמה **לא** משווים ב-SQL. PBKDF2 משתמש ב-Salt, לכן שולפים את ה-`PasswordHash` ומאמתים ב-C#
> (מחשבים את הגיבוב של הסיסמה שהוקלדה עם אותו Salt ומשווים). אם לא נמצאה שורה – "אימייל או סיסמה שגויים".

## 5. מסך פרופיל אישי
- **ניווט:** מתפריט המשתמש ← חזרה לקטלוג / היסטוריית הזמנות
- **DFD:** D1 (עדכון פרטים) ← D2 (פרטי הפרופיל)
- **ViewModel:** `ProfileViewModel` (מבוסס `Users`)

**5.1 צפייה בפרטי הפרופיל**
```csharp
// UsersRepository
public Users? GetById(int id)
```
```sql
SELECT UserId, UserName, Email, PasswordHash, FullName, Phone, Address, IsAdmin
FROM Users
WHERE UserId = @UserId;
```

**5.2 בדיקה שהאימייל החדש לא תפוס ע"י משתמש אחר**
```csharp
// UsersRepository
public bool IsEmailTakenByOther(string email, int userId)
```
```sql
SELECT COUNT(*) FROM Users WHERE Email = @Email AND UserId <> @UserId;
```

**5.3 עדכון פרטים אישיים**
```csharp
// UsersRepository
public bool Update(Users model)
```
```sql
UPDATE Users
SET UserName = @UserName, Email = @Email, FullName = @FullName, Phone = @Phone
WHERE UserId = @UserId;
```

**5.4 עדכון כתובת למשלוח**
```csharp
// UsersRepository
public bool UpdateShippingAddress(int userId, string address)
```
```sql
UPDATE Users SET Address = @Address WHERE UserId = @UserId;
```

**5.5 שינוי סיסמה** (הגיבוב החדש מחושב ב-C#)
```csharp
// UsersRepository
public bool UpdatePassword(int userId, string newPasswordHash)
```
```sql
UPDATE Users SET PasswordHash = @PasswordHash WHERE UserId = @UserId;
```

## 6. מסך עגלת קניות
- **ניווט:** מפרטי מוצר ("הוסף לעגלה") / מאייקון העגלה ← תשלום (Checkout) / חזרה לקטלוג
- **DFD:** D1 (בקשת רכישה – הוספה לעגלה)
- **ViewModel:** `CartViewModel` (`CartItems`, `Products`)

**6.1 צפייה בתכולת העגלה**
```csharp
// CartItemsRepository
public List<CartItem> GetByUser(int userId)
```
```sql
SELECT ci.CartItemId, ci.UserId, ci.ProductId, ci.Quantity,
       p.categoryId, p.ProductName, p.Price, p.StoceQuantity, p.ImageUrl
FROM CartItem AS ci INNER JOIN Products AS p ON ci.ProductId = p.productID
WHERE ci.UserId = @UserId;
```
> פרטי המוצר נכנסים ל-`CartItem.Product`, כך שבמסך אפשר להציג `item.Product.ProductName` ו-`item.Quantity * item.Product.Price`.

**6.2 סכום העגלה**
```csharp
// CartItemsRepository
public decimal GetTotal(int userId)
```
```sql
SELECT SUM(ci.Quantity * p.Price) AS CartTotal
FROM CartItem AS ci INNER JOIN Products AS p ON ci.ProductId = p.productID
WHERE ci.UserId = @UserId;
```

**6.3 בדיקה אם המוצר כבר בעגלה** (אם כן – מעדכנים כמות במקום להוסיף שורה)
```csharp
// CartItemsRepository
public CartItem? GetByProduct(int userId, int productId)
```
```sql
SELECT CartItemId, UserId, ProductId, Quantity
FROM CartItem
WHERE UserId = @UserId AND ProductId = @ProductId;
```

**6.4 בדיקת מלאי לפני הוספה** (עץ התהליכים: "הוספת מוצר לעגלה ובדיקת מלאי")
```csharp
// ProductsRepository
public int GetStock(int productId)   // מחזיר -1 אם המוצר לא קיים
```
```sql
SELECT StoceQuantity FROM Products WHERE productID = @ProductId;
```

**6.5 הוספת מוצר לעגלה**
```csharp
// RepositoryUOW
public bool AddToCart(int userId, int productId, int quantity)   // false אם אין מספיק במלאי; משתמש ב-CartItemsRepository.Create
```
> בקוד: קודם 6.3 – אם המוצר כבר בעגלה מגדילים את הכמות עם 6.6; אחר כך 6.4 – אם הכמות הכוללת גדולה מהמלאי מחזירים `false`; אחרת מוסיפים שורה:
```sql
INSERT INTO CartItem (UserId, ProductId, Quantity)
VALUES (@UserId, @ProductId, @Quantity);
```

**6.6 עדכון כמות של מוצר**
```csharp
// CartItemsRepository
public bool Update(CartItem model)   // מעדכן Quantity לפי CartItemId + UserId
```
```sql
UPDATE CartItem
SET Quantity = @Quantity
WHERE CartItemId = @CartItemId AND UserId = @UserId;
```

**6.7 הסרת מוצר מהעגלה**
```csharp
// CartItemsRepository
public bool RemoveFromCart(int cartItemId, int userId)
```
```sql
DELETE FROM CartItem WHERE CartItemId = @CartItemId AND UserId = @UserId;
```
> התנאי `AND UserId = @UserId` ב-6.6 וב-6.7 מונע ממשתמש לשנות עגלה של משתמש אחר.

## 7. מסך תשלום (Checkout)
- **ניווט:** מהעגלה ← אישור הזמנה (הצלחה) / חזרה לעגלה (חוסר מלאי)
- **DFD:** D1 (נתוני תשלום) ← D2 (אישור הזמנה); בנוסף נוצרת הזמנה שתגיע למנהל ב-D4
- **ViewModel:** `CheckoutViewModel` (`User`, `CartItems`, `Products`, `Order`, `OrderItems`)

כל שלבי 7.2–7.7 מתבצעים בפעולה אחת ב-`RepositoryUOW`, ושלבים 7.3–7.7 רצים בתוך **טרנזקציה אחת** (`OleDbTransaction`): אם שלב נכשל – `Rollback` ושום דבר לא נשמר.
```csharp
// RepositoryUOW
public int PlaceOrder(int userId, string shippingAddress, out string errorMessage)
// מחזיר את מספר ההזמנה החדשה, או 0 אם נכשל (errorMessage מסביר: חוסר מלאי / עגלה ריקה)
```
בתוך הטרנזקציה נבדקים גם מספר השורות בעגלה (`CartItemsRepository.CountByUser`) וסכום העגלה (6.2). השלבים הפנימיים:

**7.1 טעינת פרטי הלקוח וכתובת ברירת המחדל** – שאילתה 5.1 (`GetUserById`). **תכולת העגלה והסכום** – שאילתות 6.1 ו-6.2.

**7.2 בדיקת זמינות מלאי לפני רכישה** – מחזירה את המוצרים שאין מהם מספיק. אם חזרה שורה אחת או יותר – עוצרים ומציגים הודעה.
```csharp
// CartItemsRepository
public List<CartItem> GetOutOfStock(int userId)
```
```sql
SELECT ci.CartItemId, ci.UserId, ci.ProductId, ci.Quantity,
       p.categoryId, p.ProductName, p.Price, p.StoceQuantity, p.ImageUrl
FROM CartItem AS ci INNER JOIN Products AS p ON ci.ProductId = p.productID
WHERE ci.UserId = @UserId AND ci.Quantity > p.StoceQuantity;
```

**7.3 יצירת ההזמנה** (אחרי שסימולציית התשלום אושרה ב-C#; סטטוס 2 = Payment Approved)
```sql
INSERT INTO Orders (UserId, OrderDate, TotalAmount, ShippingAddress, OrderStatusId)
VALUES (@UserId, Now(), @TotalAmount, @ShippingAddress, @OrderStatusId);
```

**7.4 קבלת מספר ההזמנה שנוצרה**
```sql
SELECT @@IDENTITY;
```

**7.5 העתקת שורות העגלה לפריטי ההזמנה** (המחיר נשמר במחיר הנוכחי – `UnitPrice` = "המחיר בעת הרכישה")
```sql
INSERT INTO OrderItems (OrderId, ProductId, Quantity, UnitPrice)
SELECT @OrderId, ci.ProductId, ci.Quantity, p.Price
FROM CartItem AS ci INNER JOIN Products AS p ON ci.ProductId = p.productID
WHERE ci.UserId = @UserId;
```

**7.6 הורדת המלאי לאחר ביצוע ההזמנה**
```sql
UPDATE Products INNER JOIN CartItem ON Products.productID = CartItem.ProductId
SET Products.StoceQuantity = Products.StoceQuantity - CartItem.Quantity
WHERE CartItem.UserId = @UserId
  AND Products.StoceQuantity >= CartItem.Quantity;
```
> אם מספר השורות שעודכנו קטן ממספר השורות בעגלה – מישהו קנה את המוצר באותו רגע ⇒ `Rollback`.

**7.7 ריקון העגלה** (קיימת גם כפעולה נפרדת, לכפתור "רוקן עגלה")
```csharp
// CartItemsRepository
public int ClearCart(int userId)
```
```sql
DELETE FROM CartItem WHERE UserId = @UserId;
```

## 8. מסך אישור הזמנה (קבלה פנימית)
- **ניווט:** מ-Checkout ← היסטוריית הזמנות / חזרה לקטלוג
- **DFD:** D2 (אישור הזמנה)
- **ViewModel:** `CheckoutViewModel.Order` + `OrderItems`

**8.1 כותרת ההזמנה**
```csharp
// OrdersRepository
public Orders? GetByIdForUser(int orderId, int userId)
```
```sql
SELECT OrderId, UserId, OrderDate, TotalAmount, ShippingAddress, OrderStatusId
FROM Orders
WHERE OrderId = @OrderId AND UserId = @UserId;
```
> שם הסטטוס מוצג בעזרת רשימת הסטטוסים (15.4).
**8.2 שורות ההזמנה** – שאילתה 9.2 (`GetOrderItems`).

## 9. מסך היסטוריית הזמנות
- **ניווט:** מתפריט המשתמש / מאישור הזמנה ← פרטי הזמנה (9.1)
- **DFD:** D2 (היסטוריה וסטטוס)
- **ViewModel:** `OrderHistoryViewModel` (`Orders`, `OrderItems`, `Products`)

**9.1 רשימת ההזמנות האישיות**
```csharp
// OrdersRepository
public List<Orders> GetByUser(int userId)
```
```sql
SELECT OrderId, UserId, OrderDate, TotalAmount, ShippingAddress, OrderStatusId
FROM Orders
WHERE UserId = @UserId
ORDER BY OrderDate DESC, OrderId DESC;
```

**9.2 צפייה בפרטי הזמנה (המוצרים שבה)**
```csharp
// OrderItemsRepository
public List<OrderItems> GetByOrderForUser(int orderId, int userId)
```
```sql
SELECT oi.OrderId, oi.ProductId, oi.Quantity, oi.UnitPrice
FROM OrderItems AS oi INNER JOIN Orders AS o ON oi.OrderId = o.OrderId
WHERE oi.OrderId = @OrderId AND o.UserId = @UserId;
```
> התנאי `o.UserId = @UserId` מוודא שלקוח רואה רק הזמנות של עצמו.

**9.3 המוצרים שהופיעו בהזמנות של הלקוח** (לרשימת `Products` ב-ViewModel – שם ותמונה לכל שורה)
```csharp
// ProductsRepository
public List<Products> GetInUserOrders(int userId)
```
```sql
SELECT DISTINCT p.productID, p.categoryId, p.ProductName, p.Price, p.StoceQuantity, p.ImageUrl
FROM (Products AS p INNER JOIN OrderItems AS oi ON p.productID = oi.ProductId)
     INNER JOIN Orders AS o ON oi.OrderId = o.OrderId
WHERE o.UserId = @UserId;
```

**9.4 כל פריטי ההזמנות של הלקוח** (לרשימת `OrderItems` ב-ViewModel)
```csharp
// OrderItemsRepository
public List<OrderItems> GetByUser(int userId)
```
```sql
SELECT oi.OrderId, oi.ProductId, oi.Quantity, oi.UnitPrice
FROM OrderItems AS oi INNER JOIN Orders AS o ON oi.OrderId = o.OrderId
WHERE o.UserId = @UserId;
```

---

# חלק ג' – מנהל מערכת (אפליקציית WPF)

## 10. מסך התחברות מנהל
- **ניווט:** פתיחת האפליקציה ← דשבורד
- **DFD:** D3 (פרטי הזדהות מנהל)
- **ViewModel:** `AdminLoginViewModel`

**10.1 שליפת מנהל לפי אימייל + אימות הרשאה**
```csharp
// UsersRepository
public Users? GetAdminByEmail(string email)
```
```sql
SELECT UserId, UserName, Email, PasswordHash, FullName, Phone, Address, IsAdmin
FROM Users
WHERE Email = @Email AND IsAdmin = True;
```
> הסיסמה מאומתת ב-C# (כמו ב-4.1). לקוח רגיל לא יקבל שורה ולכן לא ייכנס.

## 11. דשבורד מנהל
- **ניווט:** מהתחברות מנהל ← ניהול מוצרים / קטגוריות / תור הזמנות / מלאי נמוך
- **DFD:** D4 (הזמנות נכנסות והתראות מלאי נמוך)
- **ViewModel:** `AdminDashboardViewModel`

**11.1 מספר המוצרים בקטלוג**
```csharp
// ProductsRepository
public int Count()
```
```sql
SELECT COUNT(*) FROM Products;
```

**11.2 מספר ההזמנות הפתוחות (שעוד לא נשלחו)**
```csharp
// OrdersRepository
public int CountOpen()
```
```sql
SELECT COUNT(*) FROM Orders WHERE OrderStatusId IN (1, 2, 3, 4, 10);
```

**11.3 מספר המוצרים במלאי נמוך** (לתג ההתראה)
```csharp
// ProductsRepository
public int CountLowStock(int threshold)
```
```sql
SELECT COUNT(*) FROM Products WHERE StoceQuantity <= @Threshold;
```

**11.4 סך ההכנסות** (ללא הזמנות שבוטלו או הוחזרו)
```csharp
// OrdersRepository
public decimal GetTotalRevenue()
```
```sql
SELECT SUM(TotalAmount) FROM Orders WHERE OrderStatusId NOT IN (@Cancelled, @Refunded);
```
> בקוד מועברים הערכים `OrdersRepository.StatusCancelled` (8) ו-`StatusRefunded` (9). ב-Access אין הערות `--` בתוך SQL.

**11.5 התראה אסינכרונית על הזמנות חדשות** – ה-WPF בודק ברקע (Timer / `Task`) אם נוספו הזמנות מאז הבדיקה הקודמת
```csharp
// OrdersRepository
public List<Orders> GetNewOrders(int lastSeenOrderId)   // ה-WPF קורא לה ברקע עם Task.Run
```
```sql
SELECT OrderId, UserId, OrderDate, TotalAmount, ShippingAddress, OrderStatusId
FROM Orders
WHERE OrderId > @LastSeenOrderId
ORDER BY OrderId;
```

## 12. מסך ניהול מוצרים
- **ניווט:** מהדשבורד ← עורך מוצר (הוספה / עריכה)
- **DFD:** D3 (עדכון מוצרים ומלאי)
- **ViewModel:** `ProductsManagementViewModel`

**12.1 הצגת רשימת המוצרים** – שאילתה 1.1 (`GetAllProducts`), כולל שם הקטגוריה.

**12.2 חיפוש מוצר לפי שם** – שאילתה 1.6 (`SearchProductsByName`).

**12.3 עדכון מחיר וכמות במלאי** (עריכה מהירה בטבלה)
```csharp
// ProductsRepository
public bool UpdatePriceAndStock(int productId, decimal price, int stockQuantity)
```
```sql
UPDATE Products
SET Price = @Price, StoceQuantity = @StockQuantity
WHERE productID = @ProductId;
```

**12.4 בדיקה אם המוצר הופיע בהזמנות** (לפני מחיקה)
```csharp
// ProductsRepository
public bool IsInOrders(int productId)
```
```sql
SELECT COUNT(*) FROM OrderItems WHERE ProductId = @ProductId;
```
> אם המוצר כבר נמכר – אי אפשר למחוק אותו (זה ישבור את היסטוריית ההזמנות). במקום זה מאפסים את המלאי עם 12.3.

**12.5 מחיקת מוצר מהקטלוג** (קודם מסירים אותו מעגלות, ואז מוחקים)
```csharp
// ProductsRepository
public bool Delete(int id)   // false אם המוצר כבר נמכר (בודק קודם את 12.4)
```
```sql
DELETE FROM CartItem WHERE ProductId = @ProductId;
```
```sql
DELETE FROM Products WHERE productID = @ProductId;
```

## 13. מסך עורך מוצר (הוספה / עריכה)
- **ניווט:** מניהול מוצרים / ממסך מלאי נמוך ← חזרה לניהול מוצרים
- **DFD:** D3 (עדכון מוצרים)
- **ViewModel:** `ProductEditorViewModel` (`Product`, `Categories`)

**13.1 טעינת הקטגוריות לרשימה הנפתחת** – שאילתה 1.2 (`GetAllCategories`).

**13.2 טעינת מוצר לעריכה**
```csharp
// ProductsRepository
public Products? GetById(int id)
```
```sql
SELECT productID, categoryId, ProductName, Price, StoceQuantity, ImageUrl
FROM Products
WHERE productID = @ProductId;
```

**13.3 בדיקה ששם המוצר לא קיים כבר**
```csharp
// ProductsRepository
public bool IsNameExists(string productName, int productId)
```
```sql
SELECT COUNT(*) FROM Products
WHERE ProductName = @ProductName AND productID <> @ProductId;
```
> בהוספה של מוצר חדש מעבירים `productId = 0`.

**13.4 הוספת מוצר חדש** (הקובץ נשמר בתיקיית התמונות בשרת, ונשמר רק הנתיב)
```csharp
// ProductsRepository
public bool Create(Products model)   // אחרי ההוספה model.productId מכיל את המזהה החדש
```
```sql
INSERT INTO Products (categoryId, ProductName, Price, StoceQuantity, ImageUrl)
VALUES (@CategoryId, @ProductName, @Price, @StockQuantity, @ImageUrl);
```
```sql
SELECT @@IDENTITY;
```

**13.5 עדכון מוצר קיים**
```csharp
// ProductsRepository
public bool Update(Products model)
```
```sql
UPDATE Products
SET categoryId = @CategoryId, ProductName = @ProductName, Price = @Price,
    StoceQuantity = @StockQuantity, ImageUrl = @ImageUrl
WHERE productID = @ProductId;
```

**13.6 העלאת / החלפת תמונת מוצר**
```csharp
// ProductsRepository
public bool UpdateImage(int productId, string imageUrl)
```
```sql
UPDATE Products SET ImageUrl = @ImageUrl WHERE productID = @ProductId;
```

## 14. מסך ניהול קטגוריות
- **ניווט:** מהדשבורד ← חזרה לדשבורד
- **DFD:** D3 (עדכון קטגוריות)
- **ViewModel:** `CategoriesManagementViewModel` (`Categories`, `Products`)

**14.1 הצגת רשימת הקטגוריות + מספר המוצרים בכל אחת**
```csharp
// CategoriesRepository
public List<(Categories Category, int ProductsCount)> GetAllWithProductsCount()
```
```sql
SELECT c.CategoryId, c.CategoryName, c.Description,
       (SELECT COUNT(*) FROM Products AS p WHERE p.categoryId = c.CategoryId) AS ProductsCount
FROM Categories AS c
ORDER BY c.CategoryName;
```

**14.2 בדיקה ששם הקטגוריה לא קיים**
```csharp
// CategoriesRepository
public bool IsNameExists(string categoryName, int categoryId)
```
```sql
SELECT COUNT(*) FROM Categories
WHERE CategoryName = @CategoryName AND CategoryId <> @CategoryId;
```

**14.3 הוספת קטגוריה**
```csharp
// CategoriesRepository
public bool Create(Categories model)   // אחרי ההוספה model.CategoryId מכיל את המזהה החדש
```
```sql
INSERT INTO Categories (CategoryName, Description)
VALUES (@CategoryName, @Description);
```

**14.4 עדכון פרטי קטגוריה**
```csharp
// CategoriesRepository
public bool Update(Categories model)
```
```sql
UPDATE Categories
SET CategoryName = @CategoryName, Description = @Description
WHERE CategoryId = @CategoryId;
```

**14.5 בדיקה אם יש מוצרים בקטגוריה** (לפני מחיקה)
```csharp
// CategoriesRepository
public int CountProducts(int categoryId)
```
```sql
SELECT COUNT(*) FROM Products WHERE categoryId = @CategoryId;
```

**14.6 מחיקת קטגוריה** (רק אם 14.5 החזיר 0 – אחרת מוצגת הודעה להעביר את המוצרים קודם; גם ה-FK במסד חוסם מחיקה כזו)
```csharp
// CategoriesRepository
public bool Delete(int id)   // false אם יש בה מוצרים
```
```sql
DELETE FROM Categories WHERE CategoryId = @CategoryId;
```

## 15. מסך תור הזמנות נכנסות (FIFO)
- **ניווט:** מהדשבורד / מהתראת הזמנה חדשה ← טיפול בהזמנה (15.1)
- **DFD:** D4 (הזמנות נכנסות) ← D3 (עדכון סטטוס)
- **ViewModel:** `OrdersManagementViewModel` (`Orders`, `OrderItems`, `Products`, `Users`)

**15.1 צפייה בתור ההזמנות הפתוחות – לפי סדר הגעה (FIFO)**
```csharp
// OrdersRepository
public Queue<Orders> GetOpenOrdersQueue()
```
```sql
SELECT OrderId, UserId, OrderDate, TotalAmount, ShippingAddress, OrderStatusId
FROM Orders
WHERE OrderStatusId IN (1, 2, 3, 4, 10)
ORDER BY OrderDate ASC, OrderId ASC;
```
> התוצאה נטענת ב-C# לתוך `Queue<Orders>` – הראשון שנכנס הוא הראשון שמטופל. פרטי הלקוח של כל הזמנה נלקחים מרשימת `Users` שב-ViewModel (15.8).

**15.2 שליפת ההזמנה הבאה בתור (ראש התור)**
```csharp
// OrdersRepository
public Orders? GetNextInQueue()
```
```sql
SELECT TOP 1 OrderId, UserId, OrderDate, TotalAmount, ShippingAddress, OrderStatusId
FROM Orders
WHERE OrderStatusId IN (1, 2, 3, 4, 10)
ORDER BY OrderDate ASC, OrderId ASC;
```

**15.3 בחירת הזמנה לטיפול – הפריטים שבה**
```csharp
// OrderItemsRepository
public List<OrderItems> GetByOrder(int orderId)
```
```sql
SELECT OrderId, ProductId, Quantity, UnitPrice
FROM OrderItems
WHERE OrderId = @OrderId;
```
> שם המוצר והמלאי הנוכחי נלקחים מרשימת `Products` שב-ViewModel (1.1).

**15.4 רשימת הסטטוסים האפשריים** (ל-ComboBox)
```csharp
// OrderStatusRepository
public List<OrderStatus> GetAll()
```
```sql
SELECT OrderStatusId, OrderStatusName FROM OrderStatus ORDER BY OrderStatusId;
```

**15.5 עדכון סטטוס ההזמנה** (למשל: 4 = Packing "נארז", 5 = Shipped "נשלח")
```csharp
// OrdersRepository
public bool UpdateStatus(int orderId, int orderStatusId)
```
```sql
UPDATE Orders SET OrderStatusId = @OrderStatusId WHERE OrderId = @OrderId;
```

**15.6 ביטול הזמנה – סטטוס Cancelled + החזרת הכמויות למלאי** (שתי השאילתות בטרנזקציה אחת)
```csharp
// RepositoryUOW
public bool CancelOrder(int orderId)   // false אם ההזמנה כבר בוטלה / הוחזרה; משתמש ב-OrdersRepository.MarkCancelled + ProductsRepository.RestoreStockForOrder
```
```sql
UPDATE Orders SET OrderStatusId = 8
WHERE OrderId = @OrderId AND OrderStatusId NOT IN (8, 9);
```
```sql
UPDATE Products INNER JOIN OrderItems ON Products.productID = OrderItems.ProductId
SET Products.StoceQuantity = Products.StoceQuantity + OrderItems.Quantity
WHERE OrderItems.OrderId = @OrderId;
```

**15.7 סינון הזמנות לפי סטטוס** (כל ההזמנות, כולל שנשלחו)
```csharp
// OrdersRepository
public List<Orders> GetByStatus(int orderStatusId)
```
```sql
SELECT OrderId, UserId, OrderDate, TotalAmount, ShippingAddress, OrderStatusId
FROM Orders
WHERE OrderStatusId = @OrderStatusId
ORDER BY OrderDate DESC;
```

**15.8 הלקוחות שיש להם הזמנות** (לרשימת `Users` ב-ViewModel – שם וטלפון של כל לקוח בתור)
```csharp
// UsersRepository
public List<Users> GetCustomersWithOrders()
```
```sql
SELECT DISTINCT u.UserId, u.UserName, u.Email, u.FullName, u.Phone, u.Address
FROM Users AS u INNER JOIN Orders AS o ON u.UserId = o.UserId;
```

## 16. מסך התראות מלאי נמוך
- **ניווט:** מהדשבורד / מהתראה ← עורך מוצר (חידוש מלאי)
- **DFD:** D4 (התראות מלאי נמוך)
- **ViewModel:** `LowStockAlertsViewModel`

**16.1 צפייה במוצרים שדורשים חידוש מלאי**
```csharp
// ProductsRepository
public List<Products> GetLowStock(int threshold)
```
```sql
SELECT productID, categoryId, ProductName, Price, StoceQuantity, ImageUrl
FROM Products
WHERE StoceQuantity <= @Threshold
ORDER BY StoceQuantity ASC, ProductName;
```

**16.2 קבלת התראה אוטומטית** – בדיקה תקופתית ברקע (אסינכרוני) עם 11.3 (`CountLowStock`); אם התוצאה גדולה מ-0 מוצגת התראה.

**16.3 מוצרים שאזלו לגמרי**
```csharp
// ProductsRepository
public List<Products> GetOutOfStock()
```
```sql
SELECT productID, categoryId, ProductName, Price, StoceQuantity, ImageUrl
FROM Products
WHERE StoceQuantity = 0
ORDER BY ProductName;
```

**16.4 חידוש מלאי מהיר** (הוספת כמות למלאי הקיים)
```csharp
// ProductsRepository
public bool AddStock(int productId, int amountToAdd)
```
```sql
UPDATE Products
SET StoceQuantity = StoceQuantity + @AmountToAdd
WHERE productID = @ProductId;
```

---

## נספח – סיכום השאילתות לפי טבלה

| טבלה | SELECT | INSERT | UPDATE | DELETE |
|---|---|---|---|---|
| Users | 3.1, 3.2, 4.1, 5.1, 5.2, 10.1, 15.8 | 3.3 | 5.3, 5.4, 5.5 | – |
| Categories | 1.2, 14.1, 14.2 | 14.3 | 14.4 | 14.6 |
| Products | 1.1–1.7, 2.1, 2.2, 6.4, 9.3, 11.1, 11.3, 12.4, 13.2, 13.3, 14.5, 16.1, 16.3 | 13.4 | 7.6, 12.3, 13.5, 13.6, 15.6, 16.4 | 12.5 |
| CartItem | 6.1, 6.2, 6.3, 7.2 | 6.5 | 6.6 | 6.7, 7.7, 12.5 |
| Orders | 8.1, 9.1, 11.2, 11.4, 11.5, 15.1, 15.2, 15.7 | 7.3 | 15.5, 15.6 | – |
| OrderItems | 9.2, 9.4, 12.4, 15.3 | 7.5 | – | – |
| OrderStatus | 15.4 | – | – | – |
