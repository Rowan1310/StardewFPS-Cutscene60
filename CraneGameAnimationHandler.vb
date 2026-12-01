Imports System
Imports System.Reflection
Imports HarmonyLib
Imports Microsoft.Xna.Framework
Imports StardewValley
Imports StardewValley.Minigames
Imports StardewModdingAPI

Public Class CraneGameAnimationHandler
    Implements IMinigameAnimationHandler

    Private Const HarmonyId As String = "Rowan1310.StardewFPS.CraneVisualSpeed"

    Private Shared _harmony As Harmony
    Private Shared _isPatched As Boolean
    Private ReadOnly _monitor As IMonitor

    Public Sub New(monitor As IMonitor)
        _monitor = monitor
    End Sub

    Public Function CanHandle(minigame As Object) As Boolean _
        Implements IMinigameAnimationHandler.CanHandle

        Return minigame IsNot Nothing AndAlso
            minigame.GetType().FullName =
                "StardewValley.Minigames.CraneGame"

    End Function

    Public Sub ApplyMultiplier(multiplier As Single) _
        Implements IMinigameAnimationHandler.ApplyMultiplier

        CraneGameDrawPatch.Multiplier =
            Math.Max(1.0F, Math.Min(3.0F, multiplier))

        If _isPatched Then
            Return
        End If

        Try
            Dim objectType As Type =
                GetType(CraneGame).GetNestedType(
                    "CraneGameObject",
                    BindingFlags.Public
                )

            If objectType Is Nothing Then
                Throw New InvalidOperationException(
                    "CraneGameObject type was not found."
                )
            End If

            Dim drawMethod As MethodInfo =
                objectType.GetMethod(
                    "Draw",
                    BindingFlags.Instance Or BindingFlags.Public
                )

            If drawMethod Is Nothing Then
                Throw New InvalidOperationException(
                    "CraneGameObject.Draw method was not found."
                )
            End If

            _harmony = New Harmony(HarmonyId)

            Dim prefixMethod As MethodInfo =
                GetType(CraneGameDrawPatch).GetMethod(
                    NameOf(CraneGameDrawPatch.Prefix),
                    BindingFlags.Public Or BindingFlags.Static
                )

            Dim postfixMethod As MethodInfo =
                GetType(CraneGameDrawPatch).GetMethod(
                    NameOf(CraneGameDrawPatch.Postfix),
                    BindingFlags.Public Or BindingFlags.Static
                )

            _harmony.Patch(
                drawMethod,
                prefix:=New HarmonyMethod(prefixMethod),
                postfix:=New HarmonyMethod(postfixMethod)
            )

            _isPatched = True


        Catch ex As Exception
            CraneGameDrawPatch.Multiplier = 1.0F
        End Try

    End Sub

    Public Sub Reset() Implements IMinigameAnimationHandler.Reset
        CraneGameDrawPatch.Multiplier = 1.0F
        CraneGameDrawPatch.ResetTracking()
    End Sub

End Class

Friend NotInheritable Class CraneGameDrawPatch

    Private Sub New()
    End Sub

    Public Shared Multiplier As Single = 1.0F

    Private Shared _trackedGame As Object
    Private Shared _trackedState As String
    Private Shared _stateStartPosition As Vector2
    Private Shared _hasStateStart As Boolean

    Public Shared Sub ResetTracking()
        _trackedGame = Nothing
        _trackedState = Nothing
        _stateStartPosition = Vector2.Zero
        _hasStateStart = False
    End Sub

    Public Shared Sub Prefix(
        __instance As Object,
        ByRef __state As CraneDrawState
    )

        If __instance Is Nothing OrElse Multiplier <= 1.001F Then
            Return
        End If

        Try
            Dim game As CraneGame =
                TryCast(Game1.currentMinigame, CraneGame)

            If game Is Nothing Then
                Return
            End If

            Dim logic As CraneGame.GameLogic =
                game.GetObjectOfType(Of CraneGame.GameLogic)()

            If logic Is Nothing Then
                Return
            End If

            Dim claw As CraneGame.Claw =
                TryCast(GetFieldValue(logic, "_claw"), CraneGame.Claw)

            If claw Is Nothing Then
                Return
            End If

            Dim target As CraneGame.CraneGameObject =
                TryCast(__instance, CraneGame.CraneGameObject)

            If target Is Nothing Then
                Return
            End If

            Dim leftArm As Object = GetFieldValue(claw, "_leftArm")
            Dim rightArm As Object = GetFieldValue(claw, "_rightArm")
            Dim grabbedPrize As CraneGame.Prize = claw.GetGrabbedPrize()

            Dim isClaw As Boolean = Object.ReferenceEquals(target, claw)
            Dim isLeftArm As Boolean = Object.ReferenceEquals(target, leftArm)
            Dim isRightArm As Boolean = Object.ReferenceEquals(target, rightArm)
            Dim isGrabbedPrize As Boolean =
                grabbedPrize IsNot Nothing AndAlso
                Object.ReferenceEquals(target, grabbedPrize)

            Dim shadow As CraneGame.Shadow =
                TryCast(target, CraneGame.Shadow)

            Dim isClawShadow As Boolean =
                shadow IsNot Nothing AndAlso
                Object.ReferenceEquals(shadow._target, claw)

            If Not (isClaw OrElse isLeftArm OrElse isRightArm OrElse
                    isGrabbedPrize OrElse isClawShadow) Then
                Return
            End If

            Dim stateName As String = logic.GetCurrentState().ToString()
            Dim offset As Vector2 =
                GetReturnMovementOffset(
                    game,
                    logic,
                    claw,
                    stateName
                )

            Dim state As New CraneDrawState()
            state.Position = target.position
            state.ZPosition = target.zPosition
            state.Rotation = target.rotation
            state.WasModified = True
            __state = state

            ' Move the rendered claw group ahead without changing game logic.
            target.position += offset

            ' Shadows follow the claw horizontally, but remain on the floor.
            If Not isClawShadow AndAlso
                (isClaw OrElse isLeftArm OrElse isRightArm OrElse isGrabbedPrize) Then

                Dim logicalZ As Single = target.zPosition

                If isGrabbedPrize Then
                    logicalZ -= grabbedPrize.GetRestingZPosition()
                End If

                Dim visualZ As Single =
                    TransformVerticalPosition(logicalZ, stateName, Multiplier)

                If isGrabbedPrize Then
                    visualZ += grabbedPrize.GetRestingZPosition()
                End If

                target.zPosition = visualZ
            End If

            ' Rotate only the two claw arms. Their actual rotations remain unchanged.
            If isLeftArm OrElse isRightArm Then
                target.rotation =
                    TransformArmRotation(
                        target.rotation,
                        stateName,
                        grabbedPrize IsNot Nothing,
                        Multiplier
                    )
            End If

        Catch
            ' Rendering patches must never interrupt the minigame.
        End Try

    End Sub

    Public Shared Sub Postfix(
        __instance As Object,
        __state As CraneDrawState
    )

        If __instance Is Nothing OrElse __state Is Nothing OrElse
            Not __state.WasModified Then
            Return
        End If

        Try
            Dim target As CraneGame.CraneGameObject =
                TryCast(__instance, CraneGame.CraneGameObject)

            If target Is Nothing Then
                Return
            End If

            target.position = __state.Position
            target.zPosition = __state.ZPosition
            target.rotation = __state.Rotation

        Catch
            ' Ignore restoration errors to avoid crashing the game renderer.
        End Try

    End Sub

    Private Shared Function GetReturnMovementOffset(
        game As CraneGame,
        logic As CraneGame.GameLogic,
        claw As CraneGame.Claw,
        stateName As String
    ) As Vector2

        If stateName <> "ClawReturn" AndAlso
            stateName <> "ClawReset" Then

            Return Vector2.Zero
        End If

        If Not Object.ReferenceEquals(_trackedGame, game) OrElse
            _trackedState <> stateName OrElse
            Not _hasStateStart Then

            _trackedGame = game
            _trackedState = stateName
            _stateStartPosition = claw.position
            _hasStateStart = True

        End If

        Dim destination As Vector2

        If stateName = "ClawReturn" Then
            destination = logic._dropPosition
        Else
            destination = logic._startPosition
        End If

        Dim totalDistance As Single =
            Vector2.Distance(_stateStartPosition, destination)

        If totalDistance <= 0.001F Then
            Return Vector2.Zero
        End If

        Dim remainingDistance As Single =
            Vector2.Distance(claw.position, destination)

        Dim progress As Single =
            1.0F - Math.Min(1.0F, remainingDistance / totalDistance)

        progress = Math.Max(0.0F, Math.Min(1.0F, progress))

        Dim acceleratedProgress As Single =
            1.0F - CSng(Math.Pow(1.0F - progress, Multiplier))

        Dim visualPosition As Vector2 =
            Vector2.Lerp(
                _stateStartPosition,
                destination,
                acceleratedProgress
            )

        Return visualPosition - claw.position

    End Function

    Private Shared Function TransformVerticalPosition(
        currentZ As Single,
        stateName As String,
        multiplier As Single
    ) As Single

        If stateName <> "ClawDescend" AndAlso
            stateName <> "ClawAscend" Then

            Return currentZ
        End If

        Dim normalized As Single =
            Math.Max(0.0F, Math.Min(1.0F, currentZ / 50.0F))

        If stateName = "ClawDescend" Then
            Return 50.0F *
                CSng(Math.Pow(normalized, multiplier))
        End If

        Return 50.0F *
            CSng(Math.Pow(normalized, 1.0F / multiplier))

    End Function

    Private Shared Function TransformArmRotation(
        currentRotation As Single,
        stateName As String,
        hasPrize As Boolean,
        multiplier As Single
    ) As Single

        Dim absoluteAngle As Single = Math.Abs(currentRotation)
        Dim normalized As Single =
            Math.Max(0.0F, Math.Min(1.0F, absoluteAngle / 40.0F))

        Dim transformed As Single = absoluteAngle

        If stateName = "ClawDescend" OrElse
            stateName = "ClawRelease" Then

            transformed = 40.0F *
                CSng(Math.Pow(normalized, 1.0F / multiplier))

        ElseIf stateName = "ClawAscend" AndAlso Not hasPrize Then

            transformed = 40.0F *
                CSng(Math.Pow(normalized, multiplier))

        End If

        Return Math.Sign(currentRotation) * transformed

    End Function

    Private Shared Function GetFieldValue(
        instance As Object,
        fieldName As String
    ) As Object

        If instance Is Nothing Then
            Return Nothing
        End If

        Dim currentType As Type = instance.GetType()

        While currentType IsNot Nothing
            Dim field As FieldInfo =
                currentType.GetField(
                    fieldName,
                    BindingFlags.Instance Or
                    BindingFlags.Public Or
                    BindingFlags.NonPublic Or
                    BindingFlags.DeclaredOnly
                )

            If field IsNot Nothing Then
                Return field.GetValue(instance)
            End If

            currentType = currentType.BaseType
        End While

        Return Nothing

    End Function

End Class

Friend Class CraneDrawState
    Public Position As Vector2
    Public ZPosition As Single
    Public Rotation As Single
    Public WasModified As Boolean
End Class
