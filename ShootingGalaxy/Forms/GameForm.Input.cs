using ShootingGalaxy.Entities;

namespace ShootingGalaxy.Forms;

/// <summary>키보드 입력 처리 (방향키 이동, R/Q/Enter)</summary>
public partial class GameForm
{
    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        // Arrow keys would otherwise be swallowed for focus navigation.
        if (keyData is Keys.Left or Keys.Right or Keys.Up or Keys.Down)
        {
            keys.Add(keyData);
            return true;
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        keys.Add(e.KeyCode);
        switch (e.KeyCode)
        {
            case Keys.Q: Close(); break;
            case Keys.R: state = State.Title; break;
            case Keys.Enter when state != State.Playing: StartGame(); break;
        }
    }

    protected override void OnKeyUp(KeyEventArgs e) => keys.Remove(e.KeyCode);

    protected override void OnDeactivate(EventArgs e) { keys.Clear(); base.OnDeactivate(e); }
}
