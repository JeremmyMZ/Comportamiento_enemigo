public class FallingState : IState
{
    private readonly PlayerMovement player;
    private readonly StateMachine machine;

    public FallingState(PlayerMovement player, StateMachine machine)
    {
        this.player = player;
        this.machine = machine;
    }

    public void Enter()
    {
        player.SetAnimatorBool(PlayerMovement.IsFallingHash, true);
    }

    public void Tick()
    {
        float airSpeed = player.IsSprinting ? player.SprintSpeed : player.MoveSpeed;
        player.MoveCharacter(player.HasMoveInput ? airSpeed : 0f);

        if (player.IsGrounded)
        {
            machine.ChangeState(player.GetGroundedState());
        }
    }

    public void Exit()
    {
        player.SetAnimatorBool(PlayerMovement.IsFallingHash, false);
    }
}
