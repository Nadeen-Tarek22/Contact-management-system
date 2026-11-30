namespace ContactManagement.Services

open ContactManagement.Models

module DeleteContact =

    let deleteContact
        (contacts: Map<int, Contact>)
        (contactId: int) =

        if Map.containsKey contactId contacts then
            Ok (Map.remove contactId contacts)
        else
            Error ["Contact not found."]
