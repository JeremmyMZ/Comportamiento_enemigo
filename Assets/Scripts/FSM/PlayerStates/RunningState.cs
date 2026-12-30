public class RunningState : IState
{
    private readonly PlayerMovement player;
    private readonly StateMachine machine;

    public RunningState(PlayerMovement player, StateMachine machine)
    {
        this.player = player;
        this.machine = machine;
    }

    public void Enter()
    {
        player.SetAnimatorBool(PlayerMovement.IsRunningHash, true);
    }

    public void Tick()
    {
        player.ResetVerticalVelocityOnGround();

        if (player.CanJump())
        {
            machine.ChangeState(player.JumpState);
            return;
        }

        if (!player.IsGrounded && player.VerticalVelocity < -0.5f)
        {
            machine.ChangeState(player.FallingState);
            return;
        }

        if (!player.HasMoveInput)
        {
            machine.ChangeState(player.IdleState);
            return;
        }

        if (!player.IsSprinting)
        {
            machine.ChangeState(player.WalkingState);
            return;
        }

        player.MoveCharacter(player.SprintSpeed);
    }

    public void Exit()
    {
        player.SetAnimatorBool(PlayerMovement.IsRunningHash, false);
    }
}
