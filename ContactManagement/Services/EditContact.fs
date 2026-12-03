namespace ContactManagement.Services

open System
open ContactManagement.Models

module EditContact =

    /// Updates an existing contact without changing the original Map.
    /// Blank fields keep their current values.
    let editContact
        (contacts: Map<int, Contact>)
        (contactId: int)
        (newName: string)
        (newPhone: string)
        (newEmail: string) : Result<Map<int, Contact>, string list> =

        match Map.tryFind contactId contacts with
        | None ->
            Error [ "Contact not found." ]
        | Some oldContact ->
            let keepCurrent (currentValue: string) (newValue: string) =
                if String.IsNullOrWhiteSpace(newValue) then
                    currentValue
                else
                    newValue.Trim()

            let updatedContact =
                { oldContact with
                    Name = keepCurrent oldContact.Name newName
                    Phone = keepCurrent oldContact.Phone newPhone
                    Email = keepCurrent oldContact.Email newEmail }

            if updatedContact = oldContact then
                Error [ "No changes were made." ]
            elif not (Validation.validateContact updatedContact) then
                Error [ "Invalid contact data. Please check Name, Phone and Email." ]
            elif
                contacts
                |> Map.exists (fun existingId existingContact ->
                    existingId <> contactId
                    && existingContact.Phone = updatedContact.Phone)
            then
                Error [ "Another contact already uses this phone number." ]
            else
                Ok (Map.add contactId updatedContact contacts)
