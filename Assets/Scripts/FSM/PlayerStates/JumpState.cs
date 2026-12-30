public class JumpState : IState
{
    private readonly PlayerMovement player;
    private readonly StateMachine machine;
    private bool hasLeftGround;

    public JumpState(PlayerMovement player, StateMachine machine)
    {
        this.player = player;
        this.machine = machine;
    }

    public void Enter()
    {
        hasLeftGround = false;
        player.ApplyJumpImpulse();
        player.SetAnimatorBool(PlayerMovement.IsJumpingHash, true);
    }

    public void Tick()
    {
        float airSpeed = player.IsSprinting ? player.SprintSpeed : player.MoveSpeed;
        player.MoveCharacter(player.HasMoveInput ? airSpeed : 0f);

        if (!player.IsGrounded)
        {
            hasLeftGround = true;
        }

        if (player.VerticalVelocity <= 0f)
        {
            if (hasLeftGround && player.IsGrounded)
            {
                machine.ChangeState(player.GetGroundedState());
                return;
            }

            if (!player.IsGrounded)
            {
                machine.ChangeState(player.FallingState);
            }
        }
    }

    public void Exit()
    {
        player.SetAnimatorBool(PlayerMovement.IsJumpingHash, false);
    }
}
