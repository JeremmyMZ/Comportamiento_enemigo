using UnityEngine;

public class IdleState : IState
{
    private readonly PlayerMovement player;
    private readonly StateMachine machine;

    private float idleTimer;
    private float nextChangeTime;
    private int currentIdleIndex;

    public IdleState(PlayerMovement player, StateMachine machine)
    {
        this.player = player;
        this.machine = machine;
    }

    public void Enter()
    {
        currentIdleIndex = 0;
        idleTimer = 0f;
        nextChangeTime = player.GetRandomIdleInterval();

        player.SetAnimatorBool(PlayerMovement.IsIdleHash, true);
        player.SetAnimatorInt(PlayerMovement.IdleIndexHash, currentIdleIndex);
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

        if (player.HasMoveInput)
        {
            machine.ChangeState(player.IsSprinting ? player.RunningState : player.WalkingState);
            return;
        }

        UpdateRandomIdle();
        player.MoveCharacter(0f);
    }

    public void Exit()
    {
        player.SetAnimatorBool(PlayerMovement.IsIdleHash, false);
    }

    private void UpdateRandomIdle()
    {
        int variantCount = player.IdleVariantCount;
        if (variantCount <= 1) return;

        idleTimer += Time.deltaTime;
        if (idleTimer < nextChangeTime) return;

        idleTimer = 0f;
        nextChangeTime = player.GetRandomIdleInterval();

        int newIndex = Random.Range(0, variantCount);
        if (newIndex == currentIdleIndex)
        {
            newIndex = (newIndex + 1) % variantCount;
        }

        currentIdleIndex = newIndex;
        player.SetAnimatorInt(PlayerMovement.IdleIndexHash, currentIdleIndex);
    }
}
