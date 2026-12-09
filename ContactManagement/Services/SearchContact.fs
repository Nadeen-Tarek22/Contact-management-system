namespace ContactManagement.Services
open ContactManagement.Models

module SearchContact =

    let searchByName
        (contacts: Map<int, Contact>)
        (name: string) =

        if not (Validation.isValidName name) then
            Error ["Name cannot be empty."]
        else
            let results =
                contacts
                |> Map.toList
                |> List.filter (fun (_, contact) ->
                    contact.Name.ToLower() = name.ToLower())

            if List.isEmpty results then
                Error ["No contact found with that name."]
            else
                Ok results


    let searchByPhone
        (contacts: Map<int, Contact>)
        (phone: string) =

        if not (Validation.isValidPhone phone) then
            Error ["Phone number cannot be empty."]
        else
            let results =
                contacts
                |> Map.toList
                |> List.filter (fun (_, contact) ->
                    contact.Phone = phone)

            if List.isEmpty results then
                Error ["No contact found with that phone number."]
            else
                Ok results
