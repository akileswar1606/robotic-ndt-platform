MODULE NdtVirtualTest

    ! Demonstration path only.
    ! Update target positions, orientations, robconf, tooldata and wobjdata
    ! to match the RobotStudio station before running.
    !
    ! extax_a is shown as a sample linear external-axis position in mm.
    ! If the station has no external axis, use 9E9 for the unused extax fields.
    ! Confirm the external-axis mapping and coordinated mechanical unit setup.

    CONST robtarget pHome := [[500,0,500],[1,0,0,0],[0,0,0,0],[0,9E9,9E9,9E9,9E9,9E9]];
    CONST robtarget pScan01 := [[500,0,300],[1,0,0,0],[0,0,0,0],[0,9E9,9E9,9E9,9E9,9E9]];
    CONST robtarget pScan02 := [[600,0,300],[1,0,0,0],[0,0,0,0],[100,9E9,9E9,9E9,9E9,9E9]];
    CONST robtarget pScan03 := [[700,0,300],[1,0,0,0],[0,0,0,0],[200,9E9,9E9,9E9,9E9,9E9]];

    PROC main()
        MoveJ pHome, v100, fine, tool0\WObj:=wobj0;
        MoveL pScan01, v50, fine, tool0\WObj:=wobj0;
        MoveL pScan02, v50, fine, tool0\WObj:=wobj0;
        MoveL pScan03, v50, fine, tool0\WObj:=wobj0;
        MoveJ pHome, v100, fine, tool0\WObj:=wobj0;
    ENDPROC

ENDMODULE
