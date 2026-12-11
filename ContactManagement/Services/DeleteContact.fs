namespace ContactManagement.Services

open ContactManagement.Models

module DeleteContact =

    /// Removes a contact by ID without mutating the original Map.
    let deleteContact
        (contacts: Map<int, Contact>)
        (contactId: int) : Result<Map<int, Contact>, string list> =

        if Map.containsKey contactId contacts then
            Ok (Map.remove contactId contacts)
        else
            Error [ "Contact not found." ]
