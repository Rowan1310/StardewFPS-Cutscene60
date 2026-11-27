
Imports System
Imports System.Reflection
Imports StardewModdingAPI
Imports StardewModdingAPI.Events
Imports StardewValley

Public Class Entry
    Inherits [Mod]

    Private _nativeTarget As TimeSpan
    Private _nativeFixedTimeStep As Boolean
    Private _nativeSettingsCaptured As Boolean = False

    Private _hasAppliedMode As Boolean = False
    Private _isNativeMode As Boolean = True

    Private Const GameplayFps As Integer = 30

    Private Shared ReadOnly Fps30 As TimeSpan =
        TimeSpan.FromSeconds(1.0R / GameplayFps)

    Private Shared ReadOnly FestivalDataField As FieldInfo =
        GetType(Event).GetField(
            "festivalData",
            BindingFlags.Instance Or BindingFlags.NonPublic
        )

    Public Overrides Sub Entry(helper As IModHelper)

        AddHandler helper.Events.GameLoop.UpdateTicked,
            AddressOf OnUpdateTicked

        Me.Monitor.Log(
            "StardewFPS-Cutscene60 initialized. Gameplay: 30 FPS.",
            LogLevel.Info
        )

    End Sub

    Private Sub OnUpdateTicked(
        sender As Object,
        e As UpdateTickedEventArgs)

        Dim runner = GameRunner.instance

        If runner Is Nothing Then
            Return
        End If

        ' Simpan pengaturan FPS native sebelum mod mengubahnya.
        If Not _nativeSettingsCaptured Then

            _nativeTarget = runner.TargetElapsedTime
            _nativeFixedTimeStep = runner.IsFixedTimeStep

            _nativeSettingsCaptured = True

            Me.Monitor.Log(
                "Native FPS settings captured.",
                LogLevel.Trace
            )

        End If

        Dim useNative As Boolean = ShouldUseNativeFPS()

        If useNative Then

            If Not _hasAppliedMode OrElse Not _isNativeMode Then

                ApplyNativeFPS(runner)

                _isNativeMode = True
                _hasAppliedMode = True

                Me.Monitor.Log(
                    "Native FPS mode activated.",
                    LogLevel.Trace
                )

            End If

        Else

            If Not _hasAppliedMode OrElse
                _isNativeMode OrElse
                runner.TargetElapsedTime <> Fps30 Then

                Apply30FPS(runner)

                _isNativeMode = False
                _hasAppliedMode = True

                Me.Monitor.Log(
                    "Gameplay FPS locked to 30.",
                    LogLevel.Trace
                )

            End If

        End If

    End Sub

    Private Shared Function ShouldUseNativeFPS() As Boolean

        ' Title screen menggunakan native FPS.
        If Not Context.IsWorldReady Then
            Return True
        End If

        ' Festival selalu menggunakan lock 30 FPS.
        If IsFestivalActive() Then
            Return False
        End If

        ' Semua minigame menggunakan native FPS,
        ' termasuk fishing minigame.
        If Game1.currentMinigame IsNot Nothing Then
            Return True
        End If

        ' Cutscene dan event biasa menggunakan native FPS.
        If Game1.CurrentEvent IsNot Nothing OrElse
            Game1.eventUp Then

            Return True

        End If

        ' Gameplay normal menggunakan 30 FPS.
        Return False

    End Function

    Private Shared Function IsFestivalActive() As Boolean

        Dim currentEvent = Game1.CurrentEvent

        If currentEvent Is Nothing Then
            Return False
        End If

        ' Festival dikenali melalui data festival
        ' pada instance Event.
        If FestivalDataField IsNot Nothing Then

            Return FestivalDataField.GetValue(currentEvent) IsNot Nothing

        End If

        Return False

    End Function

    Private Sub Apply30FPS(runner As GameRunner)

        runner.TargetElapsedTime = Fps30
        runner.IsFixedTimeStep = True

    End Sub

    Private Sub ApplyNativeFPS(runner As GameRunner)

        If Not _nativeSettingsCaptured Then
            Return
        End If

        runner.TargetElapsedTime = _nativeTarget
        runner.IsFixedTimeStep = _nativeFixedTimeStep

    End Sub

End Class
