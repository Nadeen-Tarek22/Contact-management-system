# Contact Management System (F# + Windows Forms)

A functional-first **Contact Management System** built in **F# (.NET 10 Windows)** using **Windows Forms**, immutable records, `Map<int, Contact>` storage, higher-order functions, and pattern matching.

## Features

- **Add Contact**: Validates Name, Phone (7–15 digits), and Email, trims whitespace, checks for duplicate phone numbers, and assigns the next unique ID.
- **Search Contacts**:
  - **By Name**: Case-insensitive full or partial matching.
  - **By Phone**: Exact or partial matching (formatting-insensitive for spaces/hyphens).
- **Edit Contact**: Select any contact from the table to populate fields, update details (blank fields keep current values), and prevent duplicate phone numbers.
- **Delete Contact**: Confirmation prompt before removing the selected contact.
- **Refresh / Show All**: Clears active search filters and reloads all contacts into the grid.
- **Clear Fields**: Clears input fields and resets selection mode for adding a new contact.
- **Error & Status Feedback**: Inline status banner plus modal error dialogs for validation and operation errors.

## Project Structure

- `ContactManagement/`
  - `Models/Contact.fs` — Immutable `Contact` record (`Id`, `Name`, `Phone`, `Email`).
  - `Data/ContactRepo.fs` — Initial `Map<int, Contact>` repository.
  - `Services/Validation.fs` — Null-safe validation and phone normalization helpers.
  - `Services/AddContact.fs` — Functional `addContact` returning `Result<Map<int, Contact>, string list>`.
  - `Services/SearchContact.fs` — Higher-order `searchByPredicate`, `searchByName`, `searchByPhone`, `getAllContacts`.
  - `Services/EditContact.fs` — Immutable `editContact` with duplicate phone protection.
  - `Services/DeleteContact.fs` — Immutable `deleteContact`.
  - `Services/ContactController.fs` — Integration layer connecting all services via discriminated unions (`SearchMode`, `ContactCommand`), immutable `ContactState`, and first-class operation handlers.
  - `UI/MainForm.fs` — Windows Forms GUI integrating all operations, error handling, refresh, and clear fields.
  - `Program.fs` — `[<STAThread>]` application entry point.
- `ContactManagement.Tests/`
  - `TestRunner.fs`, `ServiceTests.fs`, `IntegrationAndUiTests.fs`, `Program.fs` — Unit, integration, and end-to-end WinForms UI tests.

## Running the Application

```powershell
dotnet run --project ContactManagement\ContactManagement.fsproj
```

## Running the Tests

```powershell
dotnet run --project ContactManagement.Tests\ContactManagement.Tests.fsproj
```
