namespace ContactManagement.Services

open System
open ContactManagement.Models

module Validation =

    /// Safely trims a string, converting null to an empty string.
    let safeTrim (value: string) =
        if isNull value then "" else value.Trim()

    /// Checks that a contact or search name is non-empty.
    let isValidName (name: string) =
        not (String.IsNullOrWhiteSpace(name))

    /// Checks that a phone number contains only valid phone characters (+, digits, spaces, hyphens)
    /// and has between 7 and 15 digits.
    let isValidPhone (phone: string) =
        let trimmed = safeTrim phone
        if String.IsNullOrWhiteSpace(trimmed) then
            false
        else
            let validChars =
                trimmed
                |> Seq.mapi (fun idx ch ->
                    Char.IsDigit(ch) || ch = ' ' || ch = '-' || (ch = '+' && idx = 0))
                |> Seq.forall id

            let digitCount =
                trimmed
                |> Seq.filter Char.IsDigit
                |> Seq.length

            validChars && digitCount >= 7 && digitCount <= 15

    /// Checks that a phone search query is non-empty and contains valid phone characters.
    let isValidPhoneQuery (phone: string) =
        let trimmed = safeTrim phone
        not (String.IsNullOrWhiteSpace(trimmed))
        && (trimmed
            |> Seq.mapi (fun idx ch ->
                Char.IsDigit(ch) || ch = ' ' || ch = '-' || (ch = '+' && idx = 0))
            |> Seq.forall id)
        && (trimmed |> Seq.exists Char.IsDigit)

    /// Checks that an email has a valid format (local@domain.tld with no spaces).
    let isValidEmail (email: string) =
        let trimmed = safeTrim email
        if String.IsNullOrWhiteSpace(trimmed) || trimmed.Contains(" ") then
            false
        else
            let atIndex = trimmed.IndexOf('@')
            let lastAtIndex = trimmed.LastIndexOf('@')
            if atIndex <= 0 || atIndex <> lastAtIndex || atIndex = trimmed.Length - 1 then
                false
            else
                let domain = trimmed.Substring(atIndex + 1)
                let dotIndex = domain.IndexOf('.')
                dotIndex > 0
                && dotIndex < domain.Length - 1
                && not (domain.EndsWith("."))
                && not (domain.Contains(".."))

    /// Returns field-specific error messages for a Contact record.
    let validateContactWithErrors (contact: Contact) : string list =
        [
            if not (isValidName contact.Name) then
                "Name cannot be empty."
            if not (isValidPhone contact.Phone) then
                "Phone number must contain 7 to 15 digits (optional leading '+' or hyphens)."
            if not (isValidEmail contact.Email) then
                "Email must be a valid address (e.g. name@example.com)."
        ]

    /// Validates all fields of a Contact record.
    let validateContact (contact: Contact) =
        validateContactWithErrors contact |> List.isEmpty

    /// Normalizes a phone number to digits (preserving optional leading '+') for comparison.
    let normalizePhone (phone: string) =
        let trimmed = safeTrim phone
        trimmed
        |> Seq.filter (fun ch -> Char.IsDigit(ch) || ch = '+')
        |> Seq.toArray
        |> String
