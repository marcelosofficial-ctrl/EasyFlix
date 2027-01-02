"""Round 4 storyboards: the same OPEN and CLOSE beats and screen-only light as round 3, redrawn with the short
crab legs of make_crab. PLAYER is unchanged from round 2. Writes ../storyboard-v4/{open,close}/."""
import os
import make_crab
import make_storyboard2 as V
import make_storyboard3 as T3

T3.G = make_crab   # v3 draws through G.pose_points, G.BODY, G.legs_svg and G.FLOOR, which make_crab provides

if __name__ == '__main__':
    V.OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'storyboard-v4')
    V.write('open', T3.open_frames())
    V.write('close', T3.close_frames())
