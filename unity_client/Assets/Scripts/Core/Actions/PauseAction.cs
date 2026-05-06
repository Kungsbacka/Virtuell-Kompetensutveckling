using System;
using System.Threading.Tasks;

[Serializable]
public class PauseAction : BaseAction {
    public float duration;

    public PauseAction(float duration) {
        this.duration = duration;
    }

    protected override void OnCancel() {
    }

    public override async Task ExecuteAsync() {
        if (duration > 0) {
            await Task.Delay((int) (duration * 1000));
        }
    }
}
