namespace ContactManagement.Services

open System
open ContactManagement.Models

module SearchContact =

    /// Higher-order search helper accepting a first-class predicate function.
    let searchByPredicate
        (predicate: Contact -> bool)
        (notFoundMessage: string)
        (contacts: Map<int, Contact>) : Result<(int * Contact) list, string list> =

        let results =
            contacts
            |> Map.toList
            |> List.filter (fun (_, contact) -> predicate contact)

        if List.isEmpty results then
            Error [ notFoundMessage ]
        else
            Ok results

    /// Returns all contacts sorted by ID.
    let getAllContacts (contacts: Map<int, Contact>) : (int * Contact) list =
        contacts |> Map.toList

    /// Searches contacts by case-insensitive partial or full name match.
    let searchByName
        (contacts: Map<int, Contact>)
        (name: string) : Result<(int * Contact) list, string list> =

        let query = Validation.safeTrim name
        if not (Validation.isValidName query) then
            Error [ "Please enter a name to search." ]
        else
            searchByPredicate
                (fun contact -> contact.Name.Contains(query, StringComparison.OrdinalIgnoreCase))
                (sprintf "No contact found matching name \"%s\"." query)
                contacts

    /// Searches contacts by phone number (exact or partial match, ignoring spaces/hyphens).
    let searchByPhone
        (contacts: Map<int, Contact>)
        (phone: string) : Result<(int * Contact) list, string list> =

        let query = Validation.safeTrim phone
        if String.IsNullOrWhiteSpace(query) then
            Error [ "Please enter a phone number to search." ]
        elif not (Validation.isValidPhoneQuery query) then
            Error [ "Phone search query can only contain digits, spaces, hyphens, or a leading '+'." ]
        else
            let normalizedQuery = Validation.normalizePhone query
            searchByPredicate
                (fun contact ->
                    contact.Phone.Contains(query, StringComparison.OrdinalIgnoreCase)
                    || (Validation.normalizePhone contact.Phone).Contains(normalizedQuery))
                (sprintf "No contact found matching phone \"%s\"." query)
                contacts
