/// ============================================================
///  Member 4 - Edit Contact
///  Contact Management System (F# + Windows Forms)
///
///  Edits a contact WITHOUT changing anything in place:
///
///      old contact  ->  new contact   (record copy with `with`)
///      old Map      ->  new Map       (Map.remove + Map.add)
///
///  The old contact and the old Map still exist unchanged.
///  The GUI simply keeps the new Map that editContact returns.
/// ============================================================
module EditContact

open System
open Contact   // Member 1's data model:
               //   type Contact = { Name: string; Phone: string; Email: string }
               // Contacts are stored in a Map<string, Contact> keyed by phone number.


// ------------------------------------------------------------
// 1. Edit one field at a time.
//    `{ contact with Field = ... }` makes a COPY of the record with
//    one field changed. The original contact is never modified.
// ------------------------------------------------------------

/// Returns a new contact with a different name.
let editName (newName: string) (contact: Contact) : Contact =
    { contact with Name = newName.Trim() }

/// Returns a new contact with a different phone number.
let editPhone (newPhone: string) (contact: Contact) : Contact =
    { contact with Phone = newPhone.Trim() }

/// Returns a new contact with a different email.
let editEmail (newEmail: string) (contact: Contact) : Contact =
    { contact with Email = newEmail.Trim() }


// ------------------------------------------------------------
// 2. Check the edited contact before saving it.
// ------------------------------------------------------------

let private isDigit (c: char) = c >= '0' && c <= '9'

/// 7 to 15 digits, optionally starting with "+".
let private isValidPhone (phone: string) =
    let digits = if phone.StartsWith "+" then phone.Substring 1 else phone
    digits.Length >= 7 && digits.Length <= 15 && Seq.forall isDigit digits

/// Something like name@domain.com
let private isValidEmail (email: string) =
    match email.Split([| '@' |]) with
    | [| user; domain |] ->
        user <> ""
        && domain.Contains "."
        && not (domain.StartsWith ".")
        && not (domain.EndsWith ".")
        && not (email.Contains " ")
    | _ -> false

let private validateEdit (contact: Contact) : Result<unit, string> =
    if String.IsNullOrWhiteSpace contact.Name then Error "Name cannot be empty."
    elif not (isValidPhone contact.Phone) then Error "Phone must be 7 to 15 digits (for example 01012345678)."
    elif not (isValidEmail contact.Email) then Error "Email is not valid (for example name@gmail.com)."
    else Ok ()

/// An empty text box means "keep the current value".
let private orKeep (current: string) (input: string) =
    if String.IsNullOrWhiteSpace input then current else input


// ------------------------------------------------------------
// 3. Edit a contact inside the contact book.
// ------------------------------------------------------------

/// Edits the contact whose current phone number is `oldPhone`.
/// Leave newName / newPhone / newEmail empty to keep that field as it is.
///
/// Returns:
///   Ok newContacts   - a NEW Map with the updated contact
///   Error message    - why the edit was refused (the input Map is untouched)
let editContact
    (oldPhone: string)
    (newName: string)
    (newPhone: string)
    (newEmail: string)
    (contacts: Map<string, Contact>)
    : Result<Map<string, Contact>, string> =

    let key = oldPhone.Trim()

    match Map.tryFind key contacts with
    | None ->
        Error (sprintf "No contact found with phone number %s." key)

    | Some oldContact ->
        // old contact -> new contact, one immutable step at a time
        let newContact =
            oldContact
            |> editName  (orKeep oldContact.Name  newName)
            |> editPhone (orKeep oldContact.Phone newPhone)
            |> editEmail (orKeep oldContact.Email newEmail)

        let phoneChanged = newContact.Phone <> oldContact.Phone

        match validateEdit newContact with
        | Error message ->
            Error message

        | Ok () when newContact = oldContact ->
            Error "Nothing to change: the new values are the same as the old ones."

        | Ok () when phoneChanged && Map.containsKey newContact.Phone contacts ->
            Error (sprintf "Another contact already uses the phone number %s." newContact.Phone)

        | Ok () ->
            // The phone is the key, so remove the old entry and add the new one.
            contacts
            |> Map.remove key
            |> Map.add newContact.Phone newContact
            |> Ok


// ------------------------------------------------------------
// How the GUI (Member 6) calls this from the Edit button:
//
//   editButton.Click.Add(fun _ ->
//       match editContact selectedPhone nameBox.Text phoneBox.Text emailBox.Text contacts with
//       | Ok updated ->
//           contacts <- updated          // keep the new Map
//           refreshContactList ()
//       | Error message ->
//           MessageBox.Show(message, "Edit contact") |> ignore)
//
// In the .fsproj, EditContact.fs must come AFTER Contact.fs
// and BEFORE the GUI file:
//
//   <Compile Include="Contact.fs" />
//   <Compile Include="EditContact.fs" />
//   <Compile Include="MainForm.fs" />
// ------------------------------------------------------------
