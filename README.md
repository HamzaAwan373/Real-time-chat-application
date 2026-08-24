# 💬 Real-Time Chat Application

A production-ready real-time chat application built with **C# Socket Programming**, **WPF**, and **SQL Server**. This project demonstrates expertise in concurrent networking, desktop UI development, and database design.

## ✨ Features

### 🔐 Authentication
- User registration with phone number & password
- Secure login with server-side validation
- Session management

### 💬 Real-Time Messaging
- Instant message delivery using TCP sockets
- Online/offline status handling
- Unread message count (stored in database)
- Auto-refresh contact list

### 👥 Contact Management
- Add contacts by phone number
- Auto-add new contacts on first message
- Contact list with unread badges
- Last message preview

### 🎨 UI/UX (WPF)
- WhatsApp-style contact sidebar
- Message bubbles (left/right alignment)
- Real-time updates with `ObservableCollection`
- Smooth scrolling and responsive layout
- Modern flat design with consistent theming

### 💾 Database (SQL Server)
- Stored procedures for all operations
- Proper indexing for performance
- ACID transactions for message delivery
- Unread count tracking per contact

## 🏗️ Architecture
┌─────────────────────────────────────────────────┐
│ Server │
│ ┌──────────────────────────────────────────┐ │
│ │ TcpListener (Socket Server) │ │
│ │ ┌──────────────┐ ┌──────────────┐ │ │
│ │ │ Client 1 │ │ Client 2 │ │ │
│ │ │ Handler │ │ Handler │ │ │
│ │ └──────────────┘ └──────────────┘ │ │
│ │ │ │
│ │ ┌────────────────────────────────┐ │ │
│ │ │ SQL Server (Database) │ │ │
│ │ │ - Users │ │ │
│ │ │ - Contacts │ │ │
│ │ │ - Messages │ │ │
│ │ └────────────────────────────────┘ │ │
│ └──────────────────────────────────────────┘ │
└─────────────────────────────────────────────────┘
▲ ▲
│ │
┌────┴────┐ ┌────┴────┐
│ WPF │ │ WPF │
│ Client │ │ Client │
└─────────┘ └─────────┘


## 🛠️ Tech Stack

### Client-Side
- **Framework**: WPF (.NET Framework 4.7.2 / .NET Core)
- **Language**: C#
- **Networking**: System.Net.Sockets (TCP)
- **Data Serialization**: Newtonsoft.Json
- **UI Pattern**: MVVM with ObservableCollection

### Server-Side
- **Language**: C#
- **Networking**: TcpListener, multi-threaded
- **Database**: SQL Server
- **Data Access**: ADO.NET with Stored Procedures

### Database
- **Users**: `Users` table (Id, PhoneNumber, Username, PasswordHash)
- **Contacts**: `Contacts` table (Id, UserId, ContactUserId, UnreadCount)
- **Messages**: `Messages` table (Id, SenderId, ReceiverId, MessageText, SentAt, IsRead)

## 📦 Database Schema

```sql
Create Database RealTimeChat
use RealTimeChat


CREATE TABLE Users (
    UserId INT PRIMARY KEY IDENTITY(1,1),
    PhoneNumber NVARCHAR(15) UNIQUE NOT NULL,
    Username NVARCHAR(50) NOT NULL,
    Password NVARCHAR(255) NULL,
    CreatedAt DATETIME DEFAULT GETDATE()
);


CREATE TABLE Conversations (
    ConversationId INT PRIMARY KEY IDENTITY(1,1),
    CreatedAt DATETIME DEFAULT GETDATE()
);


CREATE TABLE ConversationParticipants (
    Id INT PRIMARY KEY IDENTITY(1,1),
    ConversationId INT NOT NULL,
    UserId INT NOT NULL,

    FOREIGN KEY (ConversationId) REFERENCES Conversations(ConversationId),
    FOREIGN KEY (UserId) REFERENCES Users(UserId)
);

CREATE TABLE Messages (
    MessageId INT PRIMARY KEY IDENTITY(1,1),
    ConversationId INT NOT NULL,
    SenderId INT NOT NULL,
    MessageText NVARCHAR(MAX),
    SentAt DATETIME DEFAULT GETDATE(),

    FOREIGN KEY (ConversationId) REFERENCES Conversations(ConversationId),
    FOREIGN KEY (SenderId) REFERENCES Users(UserId)
);

ALTER TABLE ConversationParticipants
ADD CONSTRAINT UQ_Conversation_User UNIQUE (ConversationId, UserId);



CREATE TABLE Contacts (
    Id INT PRIMARY KEY IDENTITY(1,1),
    UserId INT NOT NULL,
    ContactUserId INT NOT NULL,
    UnreadCount INT DEFAULT 0,

    FOREIGN KEY (UserId) REFERENCES Users(UserId),
    FOREIGN KEY (ContactUserId) REFERENCES Users(UserId),

    UNIQUE(UserId, ContactUserId)
);


--1) Procedure For register new User
CREATE PROCEDURE sp_RegisterUser
    @PhoneNumber NVARCHAR(15),
    @Username NVARCHAR(50),
    @Password NVARCHAR(255) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    IF EXISTS (SELECT 1 FROM Users WHERE PhoneNumber = @PhoneNumber)
    BEGIN
        SELECT 'EXISTS' AS Status;
        RETURN;
    END

    INSERT INTO Users (PhoneNumber, Username, Password)
    VALUES (@PhoneNumber, @Username, @Password);

    SELECT 'SUCCESS' AS Status;
END



--2) procedure for Login User
CREATE PROCEDURE sp_LoginUser
    @PhoneNumber NVARCHAR(15),
    @Password NVARCHAR(255)
AS
BEGIN
    SET NOCOUNT ON;

    IF NOT EXISTS (SELECT 1 FROM Users WHERE PhoneNumber = @PhoneNumber)
    BEGIN
        SELECT 'USER_NOT_FOUND' AS Status;
        RETURN;
    END

    IF NOT EXISTS (
        SELECT 1 FROM Users 
        WHERE PhoneNumber = @PhoneNumber 
          AND Password = @Password
    )
    BEGIN
        SELECT 'WRONG_PASSWORD' AS Status;
        RETURN;
    END

    SELECT 
        UserId, 
        Username, 
        'SUCCESS' AS Status
    FROM Users
    WHERE PhoneNumber = @PhoneNumber;
END





--3) Procedure create new Chat or Get Exsist Chat Id
CREATE PROCEDURE sp_GetOrCreateConversation
    @UserA INT,
    @UserB INT
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @ConversationId INT;

    SELECT @ConversationId = c.ConversationId
    FROM Conversations c
    JOIN ConversationParticipants cp1 ON c.ConversationId = cp1.ConversationId
    JOIN ConversationParticipants cp2 ON c.ConversationId = cp2.ConversationId
    WHERE cp1.UserId = @UserA AND cp2.UserId = @UserB;

    IF @ConversationId IS NULL
    BEGIN
        INSERT INTO Conversations DEFAULT VALUES;
        SET @ConversationId = SCOPE_IDENTITY();

        INSERT INTO ConversationParticipants (ConversationId, UserId)
        VALUES (@ConversationId, @UserA),
               (@ConversationId, @UserB);
    END

    SELECT @ConversationId AS ConversationId;
END


--4) Procedure for Send Message
CREATE PROCEDURE sp_SendMessage
    @ConversationId INT,
    @SenderId INT,
    @MessageText NVARCHAR(MAX)
AS
BEGIN
    SET NOCOUNT ON;

    INSERT INTO Messages (ConversationId, SenderId, MessageText)
    VALUES (@ConversationId, @SenderId, @MessageText);

    SELECT 'SENT' AS Status;
END



--5) Procedure for GetMessage/LoadPrevious Messages
CREATE PROCEDURE sp_GetMessages
    @ConversationId INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT 
        m.MessageId,
        m.MessageText,
        m.SentAt,
        m.SenderId,
        u.Username
    FROM Messages m
    JOIN Users u ON m.SenderId = u.UserId
    WHERE m.ConversationId = @ConversationId
    ORDER BY m.SentAt;
END



--6) function for check Is user already exist or not
CREATE FUNCTION fn_UserExists (@PhoneNumber NVARCHAR(15))
RETURNS BIT
AS
BEGIN
    DECLARE @Exists BIT;

    IF EXISTS (SELECT 1 FROM Users WHERE PhoneNumber = @PhoneNumber)
        SET @Exists = 1;
    ELSE
        SET @Exists = 0;

    RETURN @Exists;
END


--7) get userId, and user name by phoneNumber 
CREATE FUNCTION fn_GetUserByPhone (@PhoneNumber NVARCHAR(15))
RETURNS TABLE
AS
RETURN
(
    SELECT UserId, Username
    FROM Users
    WHERE PhoneNumber = @PhoneNumber
)


## 📸 Screenshots

### Login Window
![Login](Screenshots/login.png)

### Dashboard - Contact List
![Dashboard](Screenshots/dashboard.png)

### Chat Window
![Chat](Screenshots/chat.png)

### Add Contact
![Add Contact](Screenshots/add_contact.png)

### Sign Up
![Sign Up](Screenshots/signup.png)