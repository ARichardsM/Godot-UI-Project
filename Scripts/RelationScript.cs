using Godot;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Xml.Linq;

public partial class RelationScript : Control
{
    //Maximum number of repeat names checked
    const int MAX_REPEATS = 4;

    /// <summary> Control Child Nodes. </summary>
    class page
    {
        public Control self;
        public virtual void Visible(bool isVisible)
        {
            self.Visible = isVisible;
        }
    }

    /// <summary> View Page Handler. </summary>
    class viewPage : page
    {
        public Label name;
        public GridContainer container;

        public int[] SelectedIDs = new int[2];

        List<string> rosterNames = new List<string>();

        public bool[,] stableRelations;
        public int[,] personaRelations;

        /// <summary> On grid button press. </summary>
        public void ContainerButtonPressed(int ID)
        {
            // Find which button was selected based it's set ID
            int left = (int)Math.Floor((double)ID / Global.Data.roster.Count);
            int right = (int)Math.Floor((double)ID % Global.Data.roster.Count);

            // Show the two characters (Row and Column)
            name.Text = Global.Data.roster[left].name + " - " + Global.Data.roster[right].name;

            // Save the selected IDs
            SelectedIDs[0] = left;
            SelectedIDs[1] = right;
        }

        /// <summary> Loads the stable relations. </summary>
        public void LoadStable()
        {
            // Recreate the stable array
            stableRelations = new bool[Global.Data.roster.Count, Global.Data.roster.Count];

            //Compare every member in every group
            foreach (var group in Global.Data.groups)
            {
                for (int left = 0; left < group.member.Count; left++)
                {
                    // Skip if left member isn't in the roster
                    List<int> leftLoc = new List<int>();
                    while (leftLoc.Count < MAX_REPEATS)
                    {
                        int col = rosterNames.IndexOf(group.member[left], leftLoc.LastOrDefault(-1) + 1);

                        if (col == -1)
                            break;

                        leftLoc.Add(col);
                    }
                    if (leftLoc.Count == 0)
                        continue;

                    for (int right = 0; right < left; right++)
                    {
                        // Skip if right member isn't in the roster
                        List<int> rightLoc = new List<int>();
                        while (rightLoc.Count < MAX_REPEATS)
                        {
                            int row = rosterNames.IndexOf(group.member[right], rightLoc.LastOrDefault(-1) + 1);

                            if (row == -1)
                                break;

                            rightLoc.Add(row);
                        }
                        if (rightLoc.Count == 0)
                            continue;

                        // For every persona found, mark them in the stable array
                        foreach (int l in leftLoc)
                        {
                            foreach (int r in rightLoc)
                            {
                                stableRelations[l, r] = true;
                                stableRelations[r, l] = true;
                            }
                        }
                    }
                }
            }
        }

        /// <summary> Loads the persona relations. </summary>
        public void LoadPersona(string fileAddress)
        {
            // Recreate the persona array
            personaRelations = new int[Global.Data.roster.Count, Global.Data.roster.Count];

            // Read the data file
            string fileText = File.ReadAllText(fileAddress);

            // Split the string
            string[] fileCon = fileText.Split("\n");

            // Determine rows
            string[] fileRows = fileCon[0].Trim('\r').Split(",").Skip(1).ToArray();

            // Initialize Columns and Content
            List<string> fileCols = new List<string>();
            List<string> fileCont = new List<string>();

            // Fill Columns and Content
            for (int i = 1; i < fileCon.Length; i++)
            {
                string[] fileLine = fileCon[i].Split(",", 2);
                if (fileLine[0] != "")
                {
                    fileCols.Add(fileLine[0]);
                    fileCont.Add(fileLine[1].Trim('\r'));

                }
            }

            // For each line
            for (int i = 0; i < fileRows.Length; i++)
            {
                // Split the line by column
                string[] value = fileCont[i].Split(",");
                

                // For each column
                for (int j = 0; j < fileCols.Count(); j++)
                {
                    // Skip if the value can't be parsed
                    int relVal = 0;
                    if (!int.TryParse(value[j], out relVal))
                    {
                        continue;
                    }

                    // Skip if column member isn't in the roster
                    List<int> colLoc = new List<int>();
                    while (colLoc.Count < MAX_REPEATS)
                    {
                        int col = rosterNames.IndexOf(fileCols[j], colLoc.LastOrDefault(-1) + 1);

                        if (col == -1)
                            break;

                        colLoc.Add(col);
                    }
                    if (colLoc.Count == 0)
                        continue;


                    // Skip if row member isn't in the roster
                    List<int> rowLoc = new List<int>();
                    while (rowLoc.Count < MAX_REPEATS)
                    {
                        int row = rosterNames.IndexOf(fileRows[i], rowLoc.LastOrDefault(-1) + 1);

                        if (row == -1)
                            break;

                        rowLoc.Add(row);
                    }
                    if (rowLoc.Count == 0)
                        continue;

                    // For every persona found, set their relation in the persona array
                    foreach (int row in rowLoc)
                    {
                        foreach (int col in colLoc)
                        {
                            personaRelations[row, col] = relVal;
                            personaRelations[col, row] = relVal;
                        }
                    }
                }
            }
        }

        /// <summary> Colours the grid buttons. </summary>
        public void PaintGrid()
        {
            // Same Stable (Negative, Neutral, Positive)
            Color[] sameStable = { new Color("Orange") * 3, new Color("Blue") * 3, new Color("Purple") * 3 };
            // Different Stable (Negative, Neutral, Positive)
            Color[] diffStable = { new Color("Red") * 3, new Color(1,1,1), new Color("Green") * 3 };

            for (int left = 0; left < Global.Data.roster.Count; left++)
            {
                for (int right = 0; right < left; right++)
                {
                    int level = Math.Sign(personaRelations[left, right]) + 1;

                    int locA = (right * Global.Data.roster.Count) + left;
                    int locB = (left * Global.Data.roster.Count) + right;

                    if (stableRelations[left, right])
                    {
                        container.GetChild<Button>(locA).Modulate = sameStable[level];
                        container.GetChild<Button>(locB).Modulate = sameStable[level];
                    }
                    else
                    {
                        container.GetChild<Button>(locA).Modulate = diffStable[level];
                        container.GetChild<Button>(locB).Modulate = diffStable[level];
                    }
                }
            }
        }

        /// <summary> Prepare and add buttons to the grid container. </summary>
        public void ReadyGrid()
        {
            // Add a column for every persona
            container.Columns = Global.Data.roster.Count;

            // Add all persona names in the roster
            foreach (var persona in Global.Data.roster)
            {
                rosterNames.Add(persona.name);
            }

            // Add a button for every persona
            int idCount = 0;
            foreach (var personaL in Global.Data.roster)
            {
                foreach (var personaR in Global.Data.roster)
                {
                    // Create the 50x50 button with a unique ID
                    var temp = new Button();
                    int ID = idCount++;
                    temp.CustomMinimumSize = new Vector2(50, 50);

                    // Add signal to button 
                    temp.Pressed += () => ContainerButtonPressed(ID);
                    container.AddChild(temp);
                }
            }
        }

        /// <summary> Randomize the relation grid without logic </summary>
        public void SimpleRandom()
        {
            // For each relation
            for (int right = 0; right < Global.Data.roster.Count; right++)
            {
                for (int left = 0; left < right; left++)
                {
                    // Randomize a shift of -1, 0 or 1
                    var rand = new Random();
                    int shift = rand.Next(-1, 2);

                    // Adjust the relation
                    int relVal = personaRelations[right, left] + shift;

                    // Set the relation to the new value
                    personaRelations[right, left] = relVal;
                    personaRelations[left, right] = relVal;
                }
            }

        }
    }

    /// <summary> View Page Button Handler. </summary>
    public void ViewPageButtons(int buttonID)
    {
        switch (buttonID)
        {
            case 0:
                vp.SimpleRandom();
                vp.PaintGrid();
                break;
            case 1:
                GD.Print("TBD: Edit");
                vp.Visible(false);
                ep.Visible(true);
                ep.LoadPersona(vp.SelectedIDs, vp.personaRelations[vp.SelectedIDs[0], vp.SelectedIDs[1]], vp.stableRelations[vp.SelectedIDs[0], vp.SelectedIDs[1]]);
                break;
            case 2: // Exit
                // Return to the main menu
                GetTree().ChangeSceneToFile("Scenes/MainMenu.tscn");
                break;
        }
    }
    /// <summary> TBD: Edit Page Handler. </summary>
    class EditPage : page
    {
        // Declare headers
        public Label personaA;
        public Label personaB;

        public Label relationLabel;

        // Declare aspect text boxes
        public Label aspectsA;
        public Label aspectsB;

        /// <summary> Load the Personas' information into the display. </summary>
        public void LoadPersona(int[] ind, int rel, bool stable)
        {
            personaA.Text = Global.Data.roster[ind[0]].name;
            personaB.Text = Global.Data.roster[ind[1]].name;

            if (stable)
                relationLabel.Text = "Same Stable Level: " + rel;
            else
                relationLabel.Text = "Level: " + rel;


        }
    }

    // Declare Pages
    viewPage vp = new viewPage();
    EditPage ep = new EditPage();

    // Called when the node enters the scene tree for the first time.
    public override void _Ready()
	{
        // Initialize ViewPage Features
        vp.self = GetNode<Control>("ViewMenu");
        vp.container = GetNode<GridContainer>("ViewMenu/DataBox/GridContainer");
        vp.name = GetNode<Label>("ViewMenu/Name");

        // Initialize EditPage Features
        ep.self = GetNode<Control>("EditMenu");
        ep.personaA = GetNode<Label>("EditMenu/Options/PersonaGrid/HeaderA");
        ep.personaB = GetNode<Label>("EditMenu/Options/PersonaGrid/HeaderB");
        ep.relationLabel = GetNode<Label>("EditMenu/Options/CurrentHeader");

        // Run Initial ViewPage Functions
        vp.ReadyGrid();
        vp.LoadStable();
        Global.Data.SafeLoad("Input/RelationData.csv", vp.LoadPersona);
        vp.PaintGrid();

        // Set initial visibility
        vp.Visible(true);
        ep.Visible(false);
    }

}
