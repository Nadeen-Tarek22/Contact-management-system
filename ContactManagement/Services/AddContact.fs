namespace ContactManagement.Services

open ContactManagement.Models

module AddContact =

    /// Adds a new contact to the immutable Map after validation and duplicate-phone checks.
    let addContact
        (contacts: Map<int, Contact>)
        (name: string)
        (phone: string)
        (email: string) : Result<Map<int, Contact>, string list> =

        let nextId =
            if Map.isEmpty contacts then
                1
            else
                (contacts |> Map.toList |> List.map fst |> List.max) + 1

        let newContact =
            {
                Id = nextId
                Name = Validation.safeTrim name
                Phone = Validation.safeTrim phone
                Email = Validation.safeTrim email
            }

        match Validation.validateContactWithErrors newContact with
        | _ :: _ as errors ->
            Error errors
        | [] ->
            let normalizedNewPhone = Validation.normalizePhone newContact.Phone
            let phoneExists =
                contacts
                |> Map.exists (fun _ existing ->
                    Validation.normalizePhone existing.Phone = normalizedNewPhone)

            if phoneExists then
                Error [ "A contact with this phone number already exists." ]
            else
                Ok (Map.add nextId newContact contacts)
