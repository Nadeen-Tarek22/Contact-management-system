open System
open ContactManagement.Tests

[<EntryPoint; STAThread>]
let main _ =
    TestRunner.runSuites
        [
            "Validation Tests", ServiceTests.validationTests
            "AddContact Tests", ServiceTests.addContactTests
            "SearchContact Tests", ServiceTests.searchContactTests
            "EditContact Tests", ServiceTests.editContactTests
            "DeleteContact Tests", ServiceTests.deleteContactTests
            "Controller Integration Tests", IntegrationAndUiTests.controllerTests
            "Windows Forms UI Tests", IntegrationAndUiTests.uiTests
        ]
