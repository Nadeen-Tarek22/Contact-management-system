namespace ContactManagement.Services

open System
open ContactManagement.Models

module ContactController =

    type SearchMode =
        | ByName
        | ByPhone

    type ContactCommand =
        | Add of name: string * phone: string * email: string
        | Edit of id: int * name: string * phone: string * email: string
        | Delete of id: int

    type ContactState =
        {
            Contacts: Map<int, Contact>
            DisplayedContacts: (int * Contact) list
            ActiveFilter: (SearchMode * string) option
        }

    /// Initializes the immutable application state from a Map of contacts.
    let initState (initialContacts: Map<int, Contact>) : ContactState =
        {
            Contacts = initialContacts
            DisplayedContacts = SearchContact.getAllContacts initialContacts
            ActiveFilter = None
        }

    /// Formats a list of error messages into a clean user-facing string.
    let formatErrors (errors: string list) : string =
        match errors with
        | [] -> "An unknown error occurred."
        | [ single ] -> single
        | many ->
            many
            |> List.map (fun err -> sprintf "• %s" err)
            |> String.concat Environment.NewLine

    /// Higher-order function that applies any state-transforming contact service operation
    /// and returns a refreshed ContactState alongside a status message.
    let private applyOperation
        (operation: Map<int, Contact> -> Result<Map<int, Contact>, string list>)
        (successMessage: string)
        (state: ContactState) : Result<ContactState * string, string list> =

        match operation state.Contacts with
        | Error errors -> Error errors
        | Ok updatedContacts ->
            let refreshedState =
                {
                    Contacts = updatedContacts
                    DisplayedContacts = SearchContact.getAllContacts updatedContacts
                    ActiveFilter = None
                }
            Ok (refreshedState, successMessage)

    /// Executes Add, Edit, or Delete commands via pattern matching and first-class functions.
    let executeCommand
        (command: ContactCommand)
        (state: ContactState) : Result<ContactState * string, string list> =

        match command with
        | Add (name, phone, email) ->
            let cleanName = Validation.safeTrim name
            applyOperation
                (fun contacts -> AddContact.addContact contacts name phone email)
                (sprintf "Contact \"%s\" added successfully." cleanName)
                state

        | Edit (contactId, name, phone, email) ->
            applyOperation
                (fun contacts -> EditContact.editContact contacts contactId name phone email)
                (sprintf "Contact #%d updated successfully." contactId)
                state

        | Delete contactId ->
            applyOperation
                (fun contacts -> DeleteContact.deleteContact contacts contactId)
                (sprintf "Contact #%d deleted successfully." contactId)
                state

    /// Searches contacts by name or phone and updates DisplayedContacts.
    let searchContacts
        (mode: SearchMode)
        (query: string)
        (state: ContactState) : Result<ContactState * string, string list> =

        let searchFn =
            match mode with
            | ByName -> SearchContact.searchByName
            | ByPhone -> SearchContact.searchByPhone

        match searchFn state.Contacts query with
        | Error errors -> Error errors
        | Ok matches ->
            let updatedState =
                { state with
                    DisplayedContacts = matches
                    ActiveFilter = Some (mode, Validation.safeTrim query) }
            let message = sprintf "Found %d matching contact(s)." (List.length matches)
            Ok (updatedState, message)

    /// Clears any active search filter and reloads all contacts from the Map.
    let refreshContacts (state: ContactState) : ContactState * string =
        let refreshedState =
            { state with
                DisplayedContacts = SearchContact.getAllContacts state.Contacts
                ActiveFilter = None }
        let message = sprintf "Showing all %d contact(s)." (Map.count refreshedState.Contacts)
        refreshedState, message
