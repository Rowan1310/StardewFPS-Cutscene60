
Imports System
Imports StardewModdingAPI

Public Interface IGenericModConfigMenuApi

    Sub Register(
        modManifest As IManifest,
        reset As Action,
        save As Action,
        Optional titleScreenOnly As Boolean = False
    )

    Sub AddNumberOption(
        modManifest As IManifest,
        getValue As Func(Of Single),
        setValue As Action(Of Single),
        name As Func(Of String),
        Optional tooltip As Func(Of String) = Nothing,
        Optional min As Single? = Nothing,
        Optional max As Single? = Nothing,
        Optional interval As Single? = Nothing,
        Optional formatValue As Func(Of Single, String) = Nothing,
        Optional fieldId As String = Nothing
    )

End Interface
