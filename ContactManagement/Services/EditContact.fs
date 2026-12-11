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
                    Validation.safeTrim newValue

            let updatedContact =
                { oldContact with
                    Name = keepCurrent oldContact.Name newName
                    Phone = keepCurrent oldContact.Phone newPhone
                    Email = keepCurrent oldContact.Email newEmail }

            if updatedContact = oldContact then
                Error [ "No changes were made." ]
            else
                match Validation.validateContactWithErrors updatedContact with
                | _ :: _ as errors ->
                    Error errors
                | [] ->
                    let normalizedUpdatedPhone = Validation.normalizePhone updatedContact.Phone
                    let duplicatePhone =
                        contacts
                        |> Map.exists (fun existingId existingContact ->
                            existingId <> contactId
                            && Validation.normalizePhone existingContact.Phone = normalizedUpdatedPhone)

                    if duplicatePhone then
                        Error [ "Another contact already uses this phone number." ]
                    else
                        Ok (Map.add contactId updatedContact contacts)
