# A true 3D course shown through automatic moving cameras

The interview first chose one fixed camera showing the whole Track, so every Player could always see their own marble (§5, Q5). M2 then built a flat board with marbles locked to a plane. Both were reversed: the game is a true 3D marble race, with marbles free in all three dimensions, and the race is shown through automatic cameras. A Follow Camera smoothly keeps the Leaders (top 3 by Progress) in frame, and wide-angle Cinematic Shots give dramatic views. A fixed full view of a 3D course would make marbles tiny and hide depth, which defeats the point of 3D.

## Consequences
- A Player's marble is not always on screen during the race. Name Labels on visible marbles and the Results screen carry identification.
- Progress is measured along the Track's spline centerline, because height alone cannot rank marbles on a 3D course that turns or climbs.
- The course is built with Unity Splines (generated track meshes) and the cameras with Cinemachine 3 (requirements §13).
- The shot switching rules (which camera is live when) are still open and are decided before the camera work is finished.
