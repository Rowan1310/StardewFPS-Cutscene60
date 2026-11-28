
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

    Private Const GameplayFps As Integer = 30

    Private Const CutsceneFps As Integer = 60

    Private Shared ReadOnly Fps30 As TimeSpan =
        TimeSpan.FromSeconds(1.0R / GameplayFps)

    Private Shared ReadOnly Fps60 As TimeSpan =
        TimeSpan.FromSeconds(1.0R / CutsceneFps)

    Private Shared ReadOnly FestivalDataField As FieldInfo =
        GetType(StardewValley.Event).GetField(
            "festivalData",
            BindingFlags.Instance Or BindingFlags.NonPublic
        )

    Public Overrides Sub Entry(helper As IModHelper)

        AddHandler helper.Events.GameLoop.UpdateTicked,
            AddressOf OnUpdateTicked

        Me.Monitor.Log(
            "StardewFPS-Cutscene60 initialized.",
            LogLevel.Info
        )

    End Sub

    ' ==========================================
    ' UPDATE TICKED
    ' ==========================================

    Private Sub OnUpdateTicked(
        sender As Object,
        e As UpdateTickedEventArgs)

        Dim runner = GameRunner.instance

        If runner Is Nothing Then
            Return
        End If

        ' Capture native FPS settings.
        If Not _nativeSettingsCaptured Then

            _nativeTarget = runner.TargetElapsedTime
            _nativeFixedTimeStep = runner.IsFixedTimeStep

            _nativeSettingsCaptured = True

            Me.Monitor.Log(
                "Native FPS settings captured.",
                LogLevel.Trace
            )

        End If

        ' Title screen keeps the game's native timing.
        If Not Context.IsWorldReady Then

            If runner.TargetElapsedTime <> _nativeTarget OrElse
                runner.IsFixedTimeStep <> _nativeFixedTimeStep Then

                ApplyNativeFPS(runner)
            End If

            Return

        End If

        ' Cutscenes/events use 60 FPS. Every other in-game state uses 30 FPS.
        If ShouldUse60FPS() Then

            If runner.TargetElapsedTime <> Fps60 OrElse
                Not runner.IsFixedTimeStep Then

                Apply60FPS(runner)

                Me.Monitor.Log(
                    "Cutscene FPS locked to 60.",
                    LogLevel.Trace
                )

            End If

        Else

            If runner.TargetElapsedTime <> Fps30 OrElse
                Not runner.IsFixedTimeStep Then

                Apply30FPS(runner)

                Me.Monitor.Log(
                    "Gameplay/minigame/festival FPS locked to 30.",
                    LogLevel.Trace
                )

            End If

        End If

    End Sub

    ' ==========================================
    ' FPS MODE DETECTION
    ' ==========================================

    Private Shared Function ShouldUse60FPS() As Boolean

        ' Festivals and minigames must remain at 30 FPS, even if an event is active.
        If IsFestivalActive() Then
            Return False
        End If

        If Game1.currentMinigame IsNot Nothing Then
            Return False
        End If

        ' Ordinary events and cutscenes are locked to 60 FPS.
        Return Game1.CurrentEvent IsNot Nothing OrElse Game1.eventUp

    End Function

    ' ==========================================
    ' FESTIVAL DETECTION
    ' ==========================================

    Private Shared Function IsFestivalActive() As Boolean

        Dim currentEvent = Game1.CurrentEvent

        If currentEvent Is Nothing Then
            Return False
        End If

        If FestivalDataField Is Nothing Then
            Return False
        End If

        Try

            Dim festivalData As Object =
                FestivalDataField.GetValue(currentEvent)

            Return festivalData IsNot Nothing

        Catch
            Return False
        End Try

    End Function

    ' ==========================================
    ' FPS APPLICATION
    ' ==========================================

    Private Sub Apply30FPS(runner As GameRunner)

        runner.TargetElapsedTime = Fps30
        runner.IsFixedTimeStep = True

    End Sub

    Private Sub Apply60FPS(runner As GameRunner)

        runner.TargetElapsedTime = Fps60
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
            
