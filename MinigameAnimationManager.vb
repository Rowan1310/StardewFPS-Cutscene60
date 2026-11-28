
Imports System.Collections.Generic

Public Class MinigameAnimationManager

    Private ReadOnly _handlers As New List(Of IMinigameAnimationHandler)

    Private _activeHandler As IMinigameAnimationHandler = Nothing
    Private _activeMinigame As Object = Nothing

    Private _lastMultiplier As Single = -1.0F

    Public Sub Register(handler As IMinigameAnimationHandler)

        If handler Is Nothing Then
            Return
        End If

        _handlers.Add(handler)

    End Sub

    Public Function Update(
        minigame As Object,
        multiplier As Single
    ) As Boolean

        If minigame Is Nothing Then
            Reset()
            Return False
        End If

        multiplier = Math.Max(1.0F, Math.Min(3.0F, multiplier))

        ' Cari handler baru ketika minigame berubah.
        If Not Object.ReferenceEquals(_activeMinigame, minigame) Then

            Reset()

            For Each handler In _handlers

                If handler.CanHandle(minigame) Then

                    _activeHandler = handler
                    _activeMinigame = minigame

                    Exit For

                End If

            Next

        End If

        If _activeHandler Is Nothing Then
            Return False
        End If

        ' Terapkan hanya jika nilai multiplier berubah.
        If _lastMultiplier <> multiplier Then

            _activeHandler.ApplyMultiplier(multiplier)
            _lastMultiplier = multiplier

        End If

        Return True

    End Function

    Public Sub Reset()

        If _activeHandler IsNot Nothing Then
            _activeHandler.Reset()
        End If

        _activeHandler = Nothing
        _activeMinigame = Nothing
        _lastMultiplier = -1.0F

    End Sub

End Class
