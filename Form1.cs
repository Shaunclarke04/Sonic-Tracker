using System.Diagnostics;
using System.DirectoryServices;
using System.Linq;
using System.Reflection.Emit;
using static System.Net.WebRequestMethods;
using Label = System.Windows.Forms.Label;
using System.IO;

namespace SonicTracker
{
    public partial class Form1 : Form
    {
        private Form2 form2;
        public Form1()
        {
            InitializeComponent();
            form2 = new Form2(this);

            //Define the list of searchable labels
            searchableLabels = new List<Label>
                {
                    lblSonic1, lblSonic2, lblSonicCD, lblSonic3AndKnuckles, lblSonicAndTails,
                    lblSonicAndTails2, lblKnucklesChaotix, lblTailsAdventure, lblSonicBlast, lblSonic3DBlast,
                    lblSonicPocketAdventure, lblSonicAdventure, lblSonicAdventure2, lblSonicAdvance, lblSonicAdvance2,
                    lblSonicHeroes, lblSonicAdvance3, lblSonicRush, lblShadowTheHedgehog, lblSonic06,
                    lblSonicSecretRings, lblSonicRushAdventure, lblSonicUnleashedPS2, lblSonicUnleashedPS3, lblSonicBlackNight,
                    lblSonic4E1, lblSonicColors, lblSonicGenerations, lblSonic4E2, lblSonicLostWorld,
                    lblSonicBoomLyric, lblSonicBoomShatteredCrystal, lblSonicBoomFireIce, lblSonicMania, lblSonicForces,
                    lblSonicColorsUltimate, lblSonicFrontiers, lblSonicSuperstars, lblSonicDreamTeam, lblSonicShadowGenerations
                };

            BuildFlowingGameLayout();

            //collect all CheckedListBox controls on the form (including nested containers) for overall progress calculations
            checkListBoxes = GetAllControls(this)
                .OfType<CheckedListBox>()
                .ToList();

            //update UI based on saved settings
            FinalizeLoad();
        }

        string version = "v1.2.5";
        //Initialize the list of searchable labels
        public List<Label> searchableLabels;
        private List<CheckedListBox> checkListBoxes = new List<CheckedListBox>();
        private readonly FlowLayoutPanel flowGameContent = new FlowLayoutPanel();

        private void BuildFlowingGameLayout()
        {
            string[] checkedListBoxNames =
            {
                "clbSonicTheHedgehog1", "clbSonicTheHedgehog2", "clbSonicCD", "clbSonic3AndKnuckles",
                "clbSonicAndTails", "clbSonicAndTails2", "clbKnucklesChaotix", "clbTailsAdventure",
                "clbSonicBlast", "clbSonic3DBlast", "clbSonicPocketAdventure", "clbSonicAdventure",
                "clbSonicAdventure2", "clbSonicAdvance", "clbSonicAdvance2", "clbSonicHeroes",
                "clbSonicAdvance3", "clbSonicRush", "clbShadowTheHedgehog", "clbSonic06",
                "clbSonicSecretRings", "clbSonicRushAdventure", "clbSonicUnleashedPS2", "clbSonicUnleashedPS3",
                "clbSonicBlackNight", "clbSonic4E1", "clbSonicColors", "clbSonicGenerations",
                "clbSonic4E2", "clbSonicLostWorld", "clbSonicBoomLyric", "clbSonicBoomShatteredCrystal",
                "clbSonicBoomFireIce", "clbSonicMania", "clbSonicForces", "clbSonicColorsUltimate",
                "clbSonicFrontiers", "clbSonicSuperstars", "clbSonicDreamTeam", "clbSonicShadowGenerations"
            };

            var controls = GetAllControls(this).ToDictionary(control => control.Name);
            flowGameContent.Name = "flowGameContent";
            flowGameContent.FlowDirection = FlowDirection.TopDown;
            flowGameContent.WrapContents = false;
            flowGameContent.AutoSize = true;
            flowGameContent.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            flowGameContent.Padding = new Padding(8, 6, 8, 6);
            flowGameContent.Margin = Padding.Empty;

            PanelContent.SuspendLayout();
            PanelContent.Controls.Clear();
            PanelContent.AutoScrollMinSize = Size.Empty;
            PanelContent.Controls.Add(flowGameContent);

            for (int i = 0; i < checkedListBoxNames.Length; i++)
            {
                var checkedListBox = (CheckedListBox)controls[checkedListBoxNames[i]];
                var progressBar = (ProgressBar)controls["progBar" + checkedListBoxNames[i][3..]];
                var title = searchableLabels[i];

                var gameSection = new FlowLayoutPanel
                {
                    Name = "section" + checkedListBoxNames[i][3..],
                    FlowDirection = FlowDirection.TopDown,
                    WrapContents = false,
                    AutoSize = true,
                    AutoSizeMode = AutoSizeMode.GrowAndShrink,
                    Margin = new Padding(0, 0, 0, 20),
                    Padding = Padding.Empty
                };

                title.Margin = new Padding(0, 0, 0, 2);
                progressBar.Margin = new Padding(0, 2, 0, 0);
                progressBar.Anchor = AnchorStyles.Top | AnchorStyles.Left;

                var listHost = new Panel
                {
                    Name = "listHost" + checkedListBoxNames[i][3..],
                    Size = checkedListBox.Size,
                    Margin = Padding.Empty
                };
                checkedListBox.Location = Point.Empty;

                var resizeGrip = new Panel
                {
                    Name = "resizeGrip" + checkedListBoxNames[i][3..],
                    Size = new Size(16, 16),
                    Cursor = Cursors.SizeNWSE,
                    BackColor = SystemColors.Control,
                    AccessibleRole = AccessibleRole.Grip,
                    AccessibleName = "Resize " + title.Text + " list height",
                    Margin = new Padding(0, 0, 0, 0)
                };
                resizeGrip.Paint += (_, e) => DrawResizeGrip(e.Graphics, resizeGrip.ClientRectangle);
                listHost.Controls.Add(checkedListBox);
                listHost.Controls.Add(resizeGrip);
                listHost.Controls.SetChildIndex(resizeGrip, 0);
                AttachResizeGrip(resizeGrip, listHost, checkedListBox);

                gameSection.Controls.Add(title);
                gameSection.Controls.Add(listHost);
                gameSection.Controls.Add(progressBar);
                flowGameContent.Controls.Add(gameSection);
            }

            PanelContent.SizeChanged += (_, _) => UpdateFlowLayoutWidth();
            PanelContent.ResumeLayout(true);
            UpdateFlowLayoutWidth();
        }

        private void UpdateFlowLayoutWidth()
        {
            int contentWidth = Math.Max(100, PanelContent.ClientSize.Width - SystemInformation.VerticalScrollBarWidth);
            flowGameContent.Width = contentWidth;

            foreach (FlowLayoutPanel gameSection in flowGameContent.Controls)
            {
                gameSection.Width = Math.Max(80, contentWidth - flowGameContent.Padding.Horizontal);
                var listHost = gameSection.Controls.OfType<Panel>().Single();
                var checkedListBox = listHost.Controls.OfType<CheckedListBox>().Single();
                var resizeGrip = listHost.Controls.OfType<Panel>().Single();
                var progressBar = gameSection.Controls.OfType<ProgressBar>().Single();
                listHost.Width = gameSection.ClientSize.Width;
                checkedListBox.Size = listHost.ClientSize;
                resizeGrip.Location = new Point(listHost.ClientSize.Width - resizeGrip.Width, listHost.ClientSize.Height - resizeGrip.Height);
                resizeGrip.BringToFront();
                progressBar.Width = listHost.Width;
            }
        }

        private void AttachResizeGrip(Panel grip, Panel listHost, CheckedListBox checkedListBox)
        {
            int startY = 0;
            int startHeight = 0;
            grip.MouseEnter += (_, _) => grip.BackColor = SystemColors.ControlLight;
            grip.MouseLeave += (_, _) =>
            {
                if (!grip.Capture) grip.BackColor = SystemColors.Control;
            };
            grip.MouseDown += (_, e) =>
            {
                if (e.Button != MouseButtons.Left) return;
                startY = Cursor.Position.Y;
                startHeight = listHost.Height;
                grip.BackColor = SystemColors.ControlDark;
                grip.Capture = true;
            };
            grip.MouseMove += (_, e) =>
            {
                if (!grip.Capture) return;
                listHost.Height = Math.Clamp(startHeight + Cursor.Position.Y - startY, 48, 600);
                checkedListBox.Height = listHost.ClientSize.Height;
                grip.Location = new Point(listHost.ClientSize.Width - grip.Width, listHost.ClientSize.Height - grip.Height);
                listHost.Parent?.PerformLayout();
            };
            grip.MouseUp += (_, _) =>
            {
                grip.Capture = false;
                grip.BackColor = SystemColors.ControlLight;
            };
        }

        private static void DrawResizeGrip(Graphics graphics, Rectangle bounds)
        {
            using var pen = new Pen(SystemColors.ControlDark);
            for (int offset = 5; offset <= 13; offset += 4)
                graphics.DrawLine(pen, bounds.Right - offset, bounds.Bottom - 2, bounds.Right - 2, bounds.Bottom - offset);
        }

        //init timer
        private System.Windows.Forms.Timer searchTimer = new System.Windows.Forms.Timer();

        // Recursively enumerate controls so nested CheckedListBox instances are found
        private IEnumerable<Control> GetAllControls(Control parent)
        {
            foreach (Control c in parent.Controls)
            {
                yield return c;

                if (c.HasChildren)
                {
                    foreach (var child in GetAllControls(c))
                        yield return child;
                }
            }
        }

        //Link Definitions
        public string website = "https://www.shaunclarke.co.uk";
        public string sonic = "https://www.sonicthehedgehog.com";
        public string github = "https://github.com/Shaunclarke04/Sonic-Tracker";
        public string tb = "https://www.transcendbinary.co.uk";
        public string download = "https://www.transcendbinary.co.uk/gamesApps/sonicTracker/";
        public string help = "https://docs.transcendbinary.co.uk/software/sonic-tracker/";

        //Link Calls
        public void linkWebsite()
        {
            System.Diagnostics.Process.Start(
           new System.Diagnostics.ProcessStartInfo
           {
               FileName = website,
               UseShellExecute = true
           });
        }

        public void linkSonic()
        {
            System.Diagnostics.Process.Start(
           new System.Diagnostics.ProcessStartInfo
           {
               FileName = sonic,
               UseShellExecute = true
           });
        }

        public void linkGithub()
        {
            System.Diagnostics.Process.Start(
           new System.Diagnostics.ProcessStartInfo
           {
               FileName = github,
               UseShellExecute = true
           });
        }
        public void linkTB()
        {
            System.Diagnostics.Process.Start(
           new System.Diagnostics.ProcessStartInfo
           {
               FileName = tb,
               UseShellExecute = true
           });
        }
        public void linkDownload()
        {
            System.Diagnostics.Process.Start(
           new System.Diagnostics.ProcessStartInfo
           {
               FileName = download,
               UseShellExecute = true
           });
        }
        public void linkHelp()
        {
            System.Diagnostics.Process.Start(
          new System.Diagnostics.ProcessStartInfo
          {
              FileName = help,
              UseShellExecute = true
          });
        }

        //open settings form when the settings button is clicked
        private void btnSettings_Click(object sender, EventArgs e)
        {
            form2.Show();
        }

        //display information about the application when the info button is clicked
        private void btnInfo_Click(object sender, EventArgs e)
        {
            displayInfoBox();
        }

        //initialise search results flow layout panel & start timer
        private void tbSearch_TextChanged(object sender, EventArgs e)
        {
            flpSearchResults.Visible = tbSearch.Text != "";
            flpSearchResults.Controls.Clear();

            searchTimer.Stop();
            searchTimer.Interval = form2.SearchDelay;
            searchTimer.Tick -= SearchTimer_Tick;
            searchTimer.Tick += SearchTimer_Tick;
            searchTimer.Start();
        }

        //init search string
        private void SearchTimer_Tick(object sender, EventArgs e)
        {
            searchTimer.Stop();

            string search = tbSearch.Text.Trim();

            if (string.IsNullOrEmpty(search))
                return;

            Search(search);
        }

        //start search
        private void Search(string search)
        {
            //check each label for a match and create a button for each match
            foreach (Label label in searchableLabels)
            {
                if (label.Text.Contains(search, StringComparison.OrdinalIgnoreCase))
                {
                    Button result = new Button
                    {
                        Text = label.Text,
                        AutoSize = true
                    };

                    //add result button to search results flow layout panel
                    flpSearchResults.Controls.Add(result);

                    //jump to label and hide search results when result is clicked
                    result.Click += (s, e) =>
                    {
                        flpSearchResults.Visible = false;
                        tbSearch.Text = null;

                        PanelContent.AutoScrollPosition = new Point(0, 0);

                        PanelContent.BeginInvoke(() =>
                        {
                            Point labelPosition = flowGameContent.PointToClient(label.Parent!.PointToScreen(label.Location));
                            PanelContent.AutoScrollPosition = new Point(0, labelPosition.Y);
                        });
                    };
                }
            }
        }

        //load checked items from settings into the checked list boxes
        private void LoadCheckedItems(CheckedListBox listBox, string checkedItems)
        {
            if (!string.IsNullOrEmpty(checkedItems))
            {
                var indices = checkedItems.Split(',').Select(int.Parse).ToArray();

                foreach (var index in indices)
                {
                    if (index >= 0 && index < listBox.Items.Count)
                    {
                        listBox.SetItemChecked(index, true);
                    }
                }
            }

        }

        //update progress bars and labels based on checked items in the checked list boxes
        private void UpdateProgress(CheckedListBox clb, ProgressBar progBar, Label label, string gameTitle)
        {
            string progressReadout;
            updateProgessBars(clb, progBar);

            //check user preference for progress display and update label accordingly
            if (Properties.Settings.Default.PreferredFraction)
                progressReadout = clb.CheckedItems.Count.ToString() + "/" + clb.Items.Count.ToString();
            else
                progressReadout = progBar.Value.ToString() + "%";

            //update label text with game title and progress readout
            label.Text = gameTitle + " - " + progressReadout;
            updateOverallProgress();
        }

        //update overall progress bar based on total checked items across all checked list boxes
        public void updateOverallProgress()
        {
            int totalCheckedItems = checkListBoxes.Sum(clb => clb.CheckedItems.Count);
            int totalItems = checkListBoxes.Sum(clb => clb.Items.Count);

            progBarOverall.Value = totalItems > 0 ? (totalCheckedItems * 100) / totalItems : 0;
            lblOverallFraction.Text = totalCheckedItems.ToString() + "/" + totalItems.ToString();
            lblOverallPercentage.Text = progBarOverall.Value.ToString() + "%";
        }

        //update progress bars based on checked items in the checked list boxes
        public void updateProgessBars(CheckedListBox listBox, ProgressBar progressBar)
        {
            int totalItems = listBox.Items.Count;
            int checkedItems = listBox.CheckedItems.Count;
            progressBar.Value = totalItems > 0 ? (checkedItems * 100) / totalItems : 0;
        }

        //load progress and checked items from settings when the form is loaded
        public void FinalizeLoad()
        {
            //load checked items from settings
            LoadCheckedItems(clbSonicTheHedgehog1, Properties.Settings.Default.SonicTheHedgehog1CheckedItems);
            LoadCheckedItems(clbSonicTheHedgehog2, Properties.Settings.Default.SonicTheHedgehog2CheckedItems);
            LoadCheckedItems(clbSonicCD, Properties.Settings.Default.SonicCDCheckedItems);
            LoadCheckedItems(clbSonic3AndKnuckles, Properties.Settings.Default.Sonic3AndKnucklesCheckedItems);
            LoadCheckedItems(clbSonicAndTails, Properties.Settings.Default.SonicAndTailsCheckedItems);
            LoadCheckedItems(clbSonicAndTails2, Properties.Settings.Default.SonicAndTails2CheckedItems);
            LoadCheckedItems(clbKnucklesChaotix, Properties.Settings.Default.KnucklesChaotixCheckedItems);
            LoadCheckedItems(clbTailsAdventure, Properties.Settings.Default.TailsAdventureCheckedItems);
            LoadCheckedItems(clbSonicBlast, Properties.Settings.Default.SonicBlastCheckedItems);
            LoadCheckedItems(clbSonic3DBlast, Properties.Settings.Default.Sonic3DBlastCheckedItems);
            LoadCheckedItems(clbSonicPocketAdventure, Properties.Settings.Default.SonicPocketAdventureCheckedItems);
            LoadCheckedItems(clbSonicAdventure, Properties.Settings.Default.SonicAdventureCheckedItems);
            LoadCheckedItems(clbSonicAdventure2, Properties.Settings.Default.SonicAdventure2CheckedItems);
            LoadCheckedItems(clbSonicAdvance, Properties.Settings.Default.SonicAdvanceCheckedItems);
            LoadCheckedItems(clbSonicAdvance2, Properties.Settings.Default.SonicAdvance2CheckedItems);
            LoadCheckedItems(clbSonicHeroes, Properties.Settings.Default.SonicHeroesCheckedItems);
            LoadCheckedItems(clbSonicAdvance3, Properties.Settings.Default.SonicAdvance3CheckedItems);
            LoadCheckedItems(clbSonicRush, Properties.Settings.Default.SonicRushCheckedItems);
            LoadCheckedItems(clbShadowTheHedgehog, Properties.Settings.Default.ShadowTheHedgehogCheckedItems);
            LoadCheckedItems(clbSonic06, Properties.Settings.Default.Sonic06CheckedItems);
            LoadCheckedItems(clbSonicSecretRings, Properties.Settings.Default.SonicSecretRingsCheckedItems);
            LoadCheckedItems(clbSonicRushAdventure, Properties.Settings.Default.SonicRushAdventureCheckedItems);
            LoadCheckedItems(clbSonicUnleashedPS2, Properties.Settings.Default.SonicUnleashedPS2CheckedItems);
            LoadCheckedItems(clbSonicUnleashedPS3, Properties.Settings.Default.SonicUnleashedPS3CheckedItems);
            LoadCheckedItems(clbSonicBlackNight, Properties.Settings.Default.SonicBlackNightCheckedItems);
            LoadCheckedItems(clbSonic4E1, Properties.Settings.Default.Sonic4E1CheckedItems);
            LoadCheckedItems(clbSonicColors, Properties.Settings.Default.SonicColorsCheckedItems);
            LoadCheckedItems(clbSonicGenerations, Properties.Settings.Default.SonicGenerationsCheckedItems);
            LoadCheckedItems(clbSonic4E2, Properties.Settings.Default.Sonic4E2CheckedItems);
            LoadCheckedItems(clbSonicLostWorld, Properties.Settings.Default.SonicLostWorldCheckedItems);
            LoadCheckedItems(clbSonicBoomLyric, Properties.Settings.Default.SonicBoomLyricCheckedItems);
            LoadCheckedItems(clbSonicBoomShatteredCrystal, Properties.Settings.Default.SonicBoomShatteredCrystalCheckedItems);
            LoadCheckedItems(clbSonicBoomFireIce, Properties.Settings.Default.SonicBoomFireIceCheckedItems);
            LoadCheckedItems(clbSonicMania, Properties.Settings.Default.SonicManiaCheckedItems);
            LoadCheckedItems(clbSonicForces, Properties.Settings.Default.SonicForcesCheckedItems);
            LoadCheckedItems(clbSonicColorsUltimate, Properties.Settings.Default.SonicColorsUltimateCheckedItems);
            LoadCheckedItems(clbSonicFrontiers, Properties.Settings.Default.SonicFrontiersCheckedItems);
            LoadCheckedItems(clbSonicSuperstars, Properties.Settings.Default.SonicSuperstarsCheckedItems);
            LoadCheckedItems(clbSonicDreamTeam, Properties.Settings.Default.SonicDreamTeamCheckedItems);
            LoadCheckedItems(clbSonicShadowGenerations, Properties.Settings.Default.SonicShadowGenerationsCheckedItems);

            //update progress 
            UpdateProgress(clbSonicTheHedgehog1, progBarSonicTheHedgehog1, lblSonic1, "Sonic the Hedgehog");
            UpdateProgress(clbSonicTheHedgehog2, progBarSonicTheHedgehog2, lblSonic2, "Sonic the Hedgehog 2");
            UpdateProgress(clbSonicCD, progBarSonicCD, lblSonicCD, "Sonic CD");
            UpdateProgress(clbSonic3AndKnuckles, progBarSonic3AndKnuckles, lblSonic3AndKnuckles, "Sonic 3 and Knuckles");
            UpdateProgress(clbSonicAndTails, progBarSonicAndTails, lblSonicAndTails, "Sonic Chaos (EU/US)\nSonic && Tails (JP)");
            UpdateProgress(clbSonicAndTails2, progBarSonicAndTails2, lblSonicAndTails2, "Sonic Triple Trouble (EU/US)\nSonic && Tails 2 (JP)");
            UpdateProgress(clbKnucklesChaotix, progBarKnucklesChaotix, lblKnucklesChaotix, "Knuckles Chaotix");
            UpdateProgress(clbTailsAdventure, progBarTailsAdventure, lblTailsAdventure, "Tails Adventure");
            UpdateProgress(clbSonicBlast, progBarSonicBlast, lblSonicBlast, "Sonic Blast (EU/US)\nG Sonic (JP)");
            UpdateProgress(clbSonic3DBlast, progBarSonic3DBlast, lblSonic3DBlast, "Sonic 3D Blast (EU/US)\nSonic 3D: Flickies' Island (JP)");
            UpdateProgress(clbSonicPocketAdventure, progBarSonicPocketAdventure, lblSonicPocketAdventure, "Sonic Pocket Adventure");
            UpdateProgress(clbSonicAdventure, progBarSonicAdventure, lblSonicAdventure, "Sonic Adventure");
            UpdateProgress(clbSonicAdventure2, progBarSonicAdventure2, lblSonicAdventure2, "Sonic Adventure 2");
            UpdateProgress(clbSonicAdvance, progBarSonicAdvance, lblSonicAdvance, "Sonic Advance");
            UpdateProgress(clbSonicAdvance2, progBarSonicAdvance2, lblSonicAdvance2, "Sonic Advance 2");
            UpdateProgress(clbSonicHeroes, progBarSonicHeroes, lblSonicHeroes, "Sonic Heroes");
            UpdateProgress(clbSonicAdvance3, progBarSonicAdvance3, lblSonicAdvance3, "Sonic Advance 3");
            UpdateProgress(clbSonicRush, progBarSonicRush, lblSonicRush, "Sonic Rush");
            UpdateProgress(clbShadowTheHedgehog, progBarShadowTheHedgehog, lblShadowTheHedgehog, "Shadow The Hedgehog");
            UpdateProgress(clbSonic06, progBarSonic06, lblSonic06, "Sonic the Hedgehog // Sonic '06");
            UpdateProgress(clbSonicSecretRings, progBarSonicSecretRings, lblSonicSecretRings, "Sonic and the Secret Rings");
            UpdateProgress(clbSonicRushAdventure, progBarSonicRushAdventure, lblSonicRushAdventure, "Sonic Rush Adventure");
            UpdateProgress(clbSonicUnleashedPS2, progBarSonicUnleashedPS2, lblSonicUnleashedPS2, "Sonic Unleashed (EU/US) (PS2/Wii)\nSonic World Adventure (JP)");
            UpdateProgress(clbSonicUnleashedPS3, progBarSonicUnleashedPS3, lblSonicUnleashedPS3, "Sonic Unleashed (EU/US) (PS3/X360)\nSonic World Adventure (JP)");
            UpdateProgress(clbSonicBlackNight, progBarSonicBlackNight, lblSonicBlackNight, "Sonic and the Black Knight");
            UpdateProgress(clbSonic4E1, progBarSonic4E1, lblSonic4E1, "Sonic the Hedgehog 4: Episode I");
            UpdateProgress(clbSonicColors, progBarSonicColors, lblSonicColors, "Sonic Colors");
            UpdateProgress(clbSonicGenerations, progBarSonicGenerations, lblSonicGenerations, "Sonic Generations");
            UpdateProgress(clbSonic4E2, progBarSonic4E2, lblSonic4E2, "Sonic the Hedgehog 4: Episode II");
            UpdateProgress(clbSonicLostWorld, progBarSonicLostWorld, lblSonicLostWorld, "Sonic Lost World");
            UpdateProgress(clbSonicBoomLyric, progBarSonicBoomLyric, lblSonicBoomLyric, "Sonic Boom: Rise of Lyric (EU/US)\nSonic Toon: Ancient Treasure (JP)");
            UpdateProgress(clbSonicBoomShatteredCrystal, progBarSonicBoomShatteredCrystal, lblSonicBoomShatteredCrystal, "Sonic Boom: Shattered Crystal (EU/US)\nSonic Toon: Island Adventure (JP)");
            UpdateProgress(clbSonicBoomFireIce, progBarSonicBoomFireIce, lblSonicBoomFireIce, "Sonic Boom: Fire && Ice (EU/US)\nSonic Toon: Fire && Ice (JP)");
            UpdateProgress(clbSonicMania, progBarSonicMania, lblSonicMania, "Sonic Mania");
            UpdateProgress(clbSonicForces, progBarSonicForces, lblSonicForces, "Sonic Forces");
            UpdateProgress(clbSonicColorsUltimate, progBarSonicColorsUltimate, lblSonicColorsUltimate, "Sonic Colors: Ultimate");
            UpdateProgress(clbSonicFrontiers, progBarSonicFrontiers, lblSonicFrontiers, "Sonic Frontiers");
            UpdateProgress(clbSonicSuperstars, progBarSonicSuperstars, lblSonicSuperstars, "Sonic Superstars");
            UpdateProgress(clbSonicDreamTeam, progBarSonicDreamTeam, lblSonicDreamTeam, "Sonic Dream Team");
            UpdateProgress(clbSonicShadowGenerations, progBarSonicShadowGenerations, lblSonicShadowGenerations, "Sonic X Shadow Generations");
        }

        //Display Info Box
        public void displayInfoBox()
        {
            TaskDialog.ShowDialog(new TaskDialogPage
            {
                Caption = "About Sonic Tracker",
                Heading = "Sonic Tracker " + version,
                Text = "Personal project by Shaun Clarke\n" +
                       "Published by Transcend Binary\n\n" +
                       "Not Affiliated with Sega or Sonic Team",
                SizeToContent = true,

                Icon = TaskDialogIcon.Information,

                Expander = new TaskDialogExpander
                {
                    CollapsedButtonText = "Show licence details",
                    ExpandedButtonText = "Hide licence details",
                    Text = System.IO.File.ReadAllText(
                        Path.Combine(AppContext.BaseDirectory, "LICENSE.txt")),
                    Position = TaskDialogExpanderPosition.AfterText
                },

                Buttons = { TaskDialogButton.OK }
            });
        }

        //Footer Link Calls
        private void linkLabelWebsite_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            linkWebsite();
        }
        private void linkLabelGithub_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            linkGithub();
        }
        private void linkLabelSonic_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            linkSonic();
        }

        //Reset Save Data
        public void resetSaveData()
        {
            if (MessageBox.Show(
                "Are you sure you want to reset save data?",
                "Sonic Tracker",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning
            ) == DialogResult.Yes)
            {
                if (Directory.Exists(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)
                    + "/SonicTracker/"))
                {
                    Directory.Delete(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)
                    + "/SonicTracker/", true);
                    Application.Restart();
                }
                else
                {
                    MessageBox.Show
                    (
                        "No File Found",
                        "Error_001",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error
                    );
                }
            }
            else
            {
                return;
            }

        }

        //Check for Updates
        public void checkForUpdates()
        {
#if DEBUG
            MessageBox.Show(
                "Exception: Debug mode - Did not check for updates",
                "SonicTracker",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information
                );
#else
            Process.Start(Path.Combine(AppContext.BaseDirectory, "Updater.exe"));
#endif
        }

        //Menu Bar
        private void checkForUpdatesToolStripMenuItem_Click(object sender, EventArgs e)
        {
            checkForUpdates();
        }
        private void aboutToolStripMenuItem_Click(object sender, EventArgs e)
        {
            displayInfoBox();
        }
        private void resetSaveDataToolStripMenuItem_Click(object sender, EventArgs e)
        {
            resetSaveData();
        }
        private void openSaveFileToolStripMenuItem_Click(object sender, EventArgs e)
        {
            string? config = Directory.GetFiles(
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SonicTracker"),
                "User.Config",
                SearchOption.AllDirectories
            ).FirstOrDefault();

            if (config != null)
            {
                Process.Start("explorer.exe", $"\"{config}\"");
            }
            else
            {
                MessageBox.Show
                    (
                        "No File Found",
                        "Error_002",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error
                    );
            }
        }
        private void exitToolStripMenuItem_Click(object sender, EventArgs e)
        {
            Application.Exit();
        }
        private void websiteToolStripMenuItem_Click(object sender, EventArgs e)
        {
            linkWebsite();
        }
        private void githubToolStripMenuItem_Click(object sender, EventArgs e)
        {
            linkGithub();
        }
        private void sonicToolStripMenuItem_Click(object sender, EventArgs e)
        {
            linkSonic();
        }
        private void transcendBinaryToolStripMenuItem_Click(object sender, EventArgs e)
        {
            linkTB();
        }
        private void productPageToolStripMenuItem_Click(object sender, EventArgs e)
        {
            linkDownload();
        }
        private void helpLinkToolStripMenuItem_Click(object sender, EventArgs e)
        {
            linkHelp();
        }


        //save checked items to settings when a checked list box item is changed
        private void clbSonicTheHedgehog1_SelectedIndexChanged(object sender, EventArgs e)
        {
            var checkedItems = clbSonicTheHedgehog1.CheckedIndices.Cast<int>().ToArray();
            Properties.Settings.Default.SonicTheHedgehog1CheckedItems = string.Join(",", checkedItems);
            Properties.Settings.Default.Save();
            UpdateProgress(clbSonicTheHedgehog1, progBarSonicTheHedgehog1, lblSonic1, "Sonic the Hedgehog");
        }
        private void clbSonicTheHedgehog2_SelectedIndexChanged(object sender, EventArgs e)
        {
            var checkedItems = clbSonicTheHedgehog2.CheckedIndices.Cast<int>().ToArray();
            Properties.Settings.Default.SonicTheHedgehog2CheckedItems = string.Join(",", checkedItems);
            Properties.Settings.Default.Save();
            UpdateProgress(clbSonicTheHedgehog2, progBarSonicTheHedgehog2, lblSonic2, "Sonic the Hedgehog 2");
        }
        private void clbSonicCD_SelectedIndexChanged(object sender, EventArgs e)
        {
            var checkedItems = clbSonicCD.CheckedIndices.Cast<int>().ToArray();
            Properties.Settings.Default.SonicCDCheckedItems = string.Join(",", checkedItems);
            Properties.Settings.Default.Save();
            UpdateProgress(clbSonicCD, progBarSonicCD, lblSonicCD, "Sonic CD");
        }
        private void clbSonic3AndKnuckles_SelectedIndexChanged(object sender, EventArgs e)
        {
            var checkedItems = clbSonic3AndKnuckles.CheckedIndices.Cast<int>().ToArray();
            Properties.Settings.Default.Sonic3AndKnucklesCheckedItems = string.Join(",", checkedItems);
            Properties.Settings.Default.Save();
            UpdateProgress(clbSonic3AndKnuckles, progBarSonic3AndKnuckles, lblSonic3AndKnuckles, "Sonic 3 & Knuckles");
        }
        private void clbSonicAndTails_SelectedIndexChanged(object sender, EventArgs e)
        {
            var checkedItems = clbSonicAndTails.CheckedIndices.Cast<int>().ToArray();
            Properties.Settings.Default.SonicAndTailsCheckedItems = string.Join(",", checkedItems);
            Properties.Settings.Default.Save();
            UpdateProgress(clbSonicAndTails, progBarSonicAndTails, lblSonicAndTails, "Sonic Chaos (EU/US)\nSonic && Tails (JP)");
        }
        private void clbSonicAndTails2_SelectedIndexChanged(object sender, EventArgs e)
        {
            var checkedItems = clbSonicAndTails2.CheckedIndices.Cast<int>().ToArray();
            Properties.Settings.Default.SonicAndTails2CheckedItems = string.Join(",", checkedItems);
            Properties.Settings.Default.Save();
            UpdateProgress(clbSonicAndTails2, progBarSonicAndTails2, lblSonicAndTails2, "Sonic Triple Trouble (EU/US)\nSonic && Tails 2 (JP)");
        }
        private void clbKnucklesChaotix_SelectedIndexChanged(object sender, EventArgs e)
        {
            var checkedItems = clbKnucklesChaotix.CheckedIndices.Cast<int>().ToArray();
            Properties.Settings.Default.KnucklesChaotixCheckedItems = string.Join(",", checkedItems);
            Properties.Settings.Default.Save();
            UpdateProgress(clbKnucklesChaotix, progBarKnucklesChaotix, lblKnucklesChaotix, "Knuckles Chaotix");
        }
        private void clbTailsAdventure_SelectedIndexChanged(object sender, EventArgs e)
        {
            var checkedItems = clbTailsAdventure.CheckedIndices.Cast<int>().ToArray();
            Properties.Settings.Default.TailsAdventureCheckedItems = string.Join(",", checkedItems);
            Properties.Settings.Default.Save();
            UpdateProgress(clbTailsAdventure, progBarTailsAdventure, lblTailsAdventure, "Tails Adventure");
        }
        private void clbSonicBlast_SelectedIndexChanged(object sender, EventArgs e)
        {
            var checkedItems = clbSonicBlast.CheckedIndices.Cast<int>().ToArray();
            Properties.Settings.Default.SonicBlastCheckedItems = string.Join(",", checkedItems);
            Properties.Settings.Default.Save();
            UpdateProgress(clbSonicBlast, progBarSonicBlast, lblSonicBlast, "Sonic Blast (EU/US)\nG Sonic (JP)");
        }
        private void clbSonic3DBlast_SelectedIndexChanged(object sender, EventArgs e)
        {
            var checkedItems = clbSonic3DBlast.CheckedIndices.Cast<int>().ToArray();
            Properties.Settings.Default.Sonic3DBlastCheckedItems = string.Join(",", checkedItems);
            Properties.Settings.Default.Save();
            UpdateProgress(clbSonic3DBlast, progBarSonic3DBlast, lblSonic3DBlast, "Sonic 3D Blast (EU/US)\nSonic 3D: Flickies' Island (JP)");
        }
        private void clbSonicPocketAdventure_SelectedIndexChanged(object sender, EventArgs e)
        {
            var checkedItems = clbSonicPocketAdventure.CheckedIndices.Cast<int>().ToArray();
            Properties.Settings.Default.SonicPocketAdventureCheckedItems = string.Join(",", checkedItems);
            Properties.Settings.Default.Save();
            UpdateProgress(clbSonicPocketAdventure, progBarSonicPocketAdventure, lblSonicPocketAdventure, "Sonic Pocket Adventure");
        }
        private void clbSonicAdventure_SelectedIndexChanged(object sender, EventArgs e)
        {
            var checkedItems = clbSonicAdventure.CheckedIndices.Cast<int>().ToArray();
            Properties.Settings.Default.SonicAdventureCheckedItems = string.Join(",", checkedItems);
            Properties.Settings.Default.Save();
            UpdateProgress(clbSonicAdventure, progBarSonicAdventure, lblSonicAdventure, "Sonic Adventure");
        }
        private void clbSonicAdventure2_SelectedIndexChanged(object sender, EventArgs e)
        {
            var checkedItems = clbSonicAdventure2.CheckedIndices.Cast<int>().ToArray();
            Properties.Settings.Default.SonicAdventure2CheckedItems = string.Join(",", checkedItems);
            Properties.Settings.Default.Save();
            UpdateProgress(clbSonicAdventure2, progBarSonicAdventure2, lblSonicAdventure2, "Sonic Adventure 2");
        }
        private void clbSonicAdvance_SelectedIndexChanged(object sender, EventArgs e)
        {
            var checkedItems = clbSonicAdvance.CheckedIndices.Cast<int>().ToArray();
            Properties.Settings.Default.SonicAdvanceCheckedItems = string.Join(",", checkedItems);
            Properties.Settings.Default.Save();
            UpdateProgress(clbSonicAdvance, progBarSonicAdvance, lblSonicAdvance, "Sonic Advance");
        }
        private void clbSonicAdvance2_SelectedIndexChanged(object sender, EventArgs e)
        {
            var checkedItems = clbSonicAdvance2.CheckedIndices.Cast<int>().ToArray();
            Properties.Settings.Default.SonicAdvance2CheckedItems = string.Join(",", checkedItems);
            Properties.Settings.Default.Save();
            UpdateProgress(clbSonicAdvance2, progBarSonicAdvance2, lblSonicAdvance2, "Sonic Advance 2");
        }
        private void clbSonicHeroes_SelectedIndexChanged(object sender, EventArgs e)
        {
            var checkedItems = clbSonicHeroes.CheckedIndices.Cast<int>().ToArray();
            Properties.Settings.Default.SonicHeroesCheckedItems = string.Join(",", checkedItems);
            Properties.Settings.Default.Save();
            UpdateProgress(clbSonicHeroes, progBarSonicHeroes, lblSonicHeroes, "Sonic Heroes");
        }
        private void clbSonicAdvance3_SelectedIndexChanged(object sender, EventArgs e)
        {
            var checkedItems = clbSonicAdvance3.CheckedIndices.Cast<int>().ToArray();
            Properties.Settings.Default.SonicAdvance3CheckedItems = string.Join(",", checkedItems);
            Properties.Settings.Default.Save();
            UpdateProgress(clbSonicAdvance3, progBarSonicAdvance3, lblSonicAdvance3, "Sonic Advance 3");
        }
        private void clbSonicRush_SelectedIndexChanged(object sender, EventArgs e)
        {
            var checkedItems = clbSonicRush.CheckedIndices.Cast<int>().ToArray();
            Properties.Settings.Default.SonicRushCheckedItems = string.Join(",", checkedItems);
            Properties.Settings.Default.Save();
            UpdateProgress(clbSonicRush, progBarSonicRush, lblSonicRush, "Sonic Rush");
        }
        private void clbShadowTheHedgehog_SelectedIndexChanged(object sender, EventArgs e)
        {
            var checkedItems = clbShadowTheHedgehog.CheckedIndices.Cast<int>().ToArray();
            Properties.Settings.Default.ShadowTheHedgehogCheckedItems = string.Join(",", checkedItems);
            Properties.Settings.Default.Save();
            UpdateProgress(clbShadowTheHedgehog, progBarShadowTheHedgehog, lblShadowTheHedgehog, "Shadow The Hedgehog");
        }
        private void clbSonic06_SelectedIndexChanged(object sender, EventArgs e)
        {
            var checkedItems = clbSonic06.CheckedIndices.Cast<int>().ToArray();
            Properties.Settings.Default.Sonic06CheckedItems = string.Join(",", checkedItems);
            Properties.Settings.Default.Save();
            UpdateProgress(clbSonic06, progBarSonic06, lblSonic06, "Sonic the Hedgehog // Sonic '06");
        }
        private void clbSonicSecretRings_SelectedIndexChanged(object sender, EventArgs e)
        {
            var checkedItems = clbSonicSecretRings.CheckedIndices.Cast<int>().ToArray();
            Properties.Settings.Default.SonicSecretRingsCheckedItems = string.Join(",", checkedItems);
            Properties.Settings.Default.Save();
            UpdateProgress(clbSonicSecretRings, progBarSonicSecretRings, lblSonicSecretRings, "Sonic and the Secret Rings");
        }
        private void clbSonicRushAdventure_SelectedIndexChanged(object sender, EventArgs e)
        {
            var checkedItems = clbSonicRushAdventure.CheckedIndices.Cast<int>().ToArray();
            Properties.Settings.Default.SonicRushAdventureCheckedItems = string.Join(",", checkedItems);
            Properties.Settings.Default.Save();
            UpdateProgress(clbSonicRushAdventure, progBarSonicRushAdventure, lblSonicRushAdventure, "Sonic Rush Adventure");
        }
        private void clbSonicUnleashedPS2_SelectedIndexChanged(object sender, EventArgs e)
        {
            var checkedItems = clbSonicUnleashedPS2.CheckedIndices.Cast<int>().ToArray();
            Properties.Settings.Default.SonicUnleashedPS2CheckedItems = string.Join(",", checkedItems);
            Properties.Settings.Default.Save();
            UpdateProgress(clbSonicUnleashedPS2, progBarSonicUnleashedPS2, lblSonicUnleashedPS2, "Sonic Unleashed (EU/US) (PS2/Wii)\nSonic World Adventure (JP)");
        }
        private void clbSonicUnleashedPS3_SelectedIndexChanged(object sender, EventArgs e)
        {
            var checkedItems = clbSonicUnleashedPS3.CheckedIndices.Cast<int>().ToArray();
            Properties.Settings.Default.SonicUnleashedPS3CheckedItems = string.Join(",", checkedItems);
            Properties.Settings.Default.Save();
            UpdateProgress(clbSonicUnleashedPS3, progBarSonicUnleashedPS3, lblSonicUnleashedPS3, "Sonic Unleashed (EU/US) (PS3/X360)\nSonic World Adventure (JP)");
        }
        private void clbSonicBlackNight_SelectedIndexChanged(object sender, EventArgs e)
        {
            var checkedItems = clbSonicBlackNight.CheckedIndices.Cast<int>().ToArray();
            Properties.Settings.Default.SonicBlackNightCheckedItems = string.Join(",", checkedItems);
            Properties.Settings.Default.Save();
            UpdateProgress(clbSonicBlackNight, progBarSonicBlackNight, lblSonicBlackNight, "Sonic and the Black Knight");
        }
        private void clbSonic4E1_SelectedIndexChanged(object sender, EventArgs e)
        {
            var checkedItems = clbSonic4E1.CheckedIndices.Cast<int>().ToArray();
            Properties.Settings.Default.Sonic4E1CheckedItems = string.Join(",", checkedItems);
            Properties.Settings.Default.Save();
            UpdateProgress(clbSonic4E1, progBarSonic4E1, lblSonic4E1, "Sonic the Hedgehog 4: Episode I");
        }
        private void clbSonicColors_SelectedIndexChanged(object sender, EventArgs e)
        {
            var checkedItems = clbSonicColors.CheckedIndices.Cast<int>().ToArray();
            Properties.Settings.Default.SonicColorsCheckedItems = string.Join(",", checkedItems);
            Properties.Settings.Default.Save();
            UpdateProgress(clbSonicColors, progBarSonicColors, lblSonicColors, "Sonic Colors");
        }
        private void clbSonicGenerations_SelectedIndexChanged(object sender, EventArgs e)
        {
            var checkedItems = clbSonicGenerations.CheckedIndices.Cast<int>().ToArray();
            Properties.Settings.Default.SonicGenerationsCheckedItems = string.Join(",", checkedItems);
            Properties.Settings.Default.Save();
            UpdateProgress(clbSonicGenerations, progBarSonicGenerations, lblSonicGenerations, "Sonic Generations");
        }
        private void clbSonic4E2_SelectedIndexChanged(object sender, EventArgs e)
        {
            var checkedItems = clbSonic4E2.CheckedIndices.Cast<int>().ToArray();
            Properties.Settings.Default.Sonic4E2CheckedItems = string.Join(",", checkedItems);
            Properties.Settings.Default.Save();
            UpdateProgress(clbSonic4E2, progBarSonic4E2, lblSonic4E2, "Sonic the Hedgehog 4: Episode II");
        }
        private void clbSonicLostWorld_SelectedIndexChanged(object sender, EventArgs e)
        {
            var checkedItems = clbSonicLostWorld.CheckedIndices.Cast<int>().ToArray();
            Properties.Settings.Default.SonicLostWorldCheckedItems = string.Join(",", checkedItems);
            Properties.Settings.Default.Save();
            UpdateProgress(clbSonicLostWorld, progBarSonicLostWorld, lblSonicLostWorld, "Sonic Lost World");
        }
        private void clbSonicBoomLyric_SelectedIndexChanged(object sender, EventArgs e)
        {
            var checkedItems = clbSonicBoomLyric.CheckedIndices.Cast<int>().ToArray();
            Properties.Settings.Default.SonicBoomLyricCheckedItems = string.Join(",", checkedItems);
            Properties.Settings.Default.Save();
            UpdateProgress(clbSonicBoomLyric, progBarSonicBoomLyric, lblSonicBoomLyric, "Sonic Boom: Rise of Lyric (EU/US)\nSonic Toon: Ancient Treasure (JP)");
        }
        private void clbSonicBoomShatteredCrystal_SelectedIndexChanged(object sender, EventArgs e)
        {
            var checkedItems = clbSonicBoomShatteredCrystal.CheckedIndices.Cast<int>().ToArray();
            Properties.Settings.Default.SonicBoomShatteredCrystalCheckedItems = string.Join(",", checkedItems);
            Properties.Settings.Default.Save();
            UpdateProgress(clbSonicBoomShatteredCrystal, progBarSonicBoomShatteredCrystal, lblSonicBoomShatteredCrystal, "Sonic Boom: Shattered Crystal (EU/US)\nSonic Toon: Island Adventure (JP)");
        }
        private void clbSonicBoomFireIce_SelectedIndexChanged(object sender, EventArgs e)
        {
            var checkedItems = clbSonicBoomFireIce.CheckedIndices.Cast<int>().ToArray();
            Properties.Settings.Default.SonicBoomFireIceCheckedItems = string.Join(",", checkedItems);
            Properties.Settings.Default.Save();
            UpdateProgress(clbSonicBoomFireIce, progBarSonicBoomFireIce, lblSonicBoomFireIce, "Sonic Boom: Fire && Ice (EU/US)\nSonic Toon: Fire && Ice (JP)");
        }
        private void clbSonicMania_SelectedIndexChanged(object sender, EventArgs e)
        {
            var checkedItems = clbSonicMania.CheckedIndices.Cast<int>().ToArray();
            Properties.Settings.Default.SonicManiaCheckedItems = string.Join(",", checkedItems);
            Properties.Settings.Default.Save();
            UpdateProgress(clbSonicMania, progBarSonicMania, lblSonicMania, "Sonic Mania");
        }
        private void clbSonicForces_SelectedIndexChanged(object sender, EventArgs e)
        {
            var checkedItems = clbSonicForces.CheckedIndices.Cast<int>().ToArray();
            Properties.Settings.Default.SonicForcesCheckedItems = string.Join(",", checkedItems);
            Properties.Settings.Default.Save();
            UpdateProgress(clbSonicForces, progBarSonicForces, lblSonicForces, "Sonic Forces");
        }
        private void clbSonicColorsUltimate_SelectedIndexChanged(object sender, EventArgs e)
        {
            var checkedItems = clbSonicColorsUltimate.CheckedIndices.Cast<int>().ToArray();
            Properties.Settings.Default.SonicColorsUltimateCheckedItems = string.Join(",", checkedItems);
            Properties.Settings.Default.Save();
            UpdateProgress(clbSonicColorsUltimate, progBarSonicColorsUltimate, lblSonicColorsUltimate, "Sonic Colors: Ultimate");
        }
        private void clbSonicFrontiers_SelectedIndexChanged(object sender, EventArgs e)
        {
            var checkedItems = clbSonicFrontiers.CheckedIndices.Cast<int>().ToArray();
            Properties.Settings.Default.SonicFrontiersCheckedItems = string.Join(",", checkedItems);
            Properties.Settings.Default.Save();
            UpdateProgress(clbSonicFrontiers, progBarSonicFrontiers, lblSonicFrontiers, "Sonic Frontiers");
        }
        private void clbSonicSuperstars_SelectedIndexChanged(object sender, EventArgs e)
        {
            var checkedItems = clbSonicSuperstars.CheckedIndices.Cast<int>().ToArray();
            Properties.Settings.Default.SonicSuperstarsCheckedItems = string.Join(",", checkedItems);
            Properties.Settings.Default.Save();
            UpdateProgress(clbSonicSuperstars, progBarSonicSuperstars, lblSonicSuperstars, "Sonic Superstars");
        }
        private void clbSonicDreamTeam_SelectedIndexChanged(object sender, EventArgs e)
        {
            var checkedItems = clbSonicDreamTeam.CheckedIndices.Cast<int>().ToArray();
            Properties.Settings.Default.SonicDreamTeamCheckedItems = string.Join(",", checkedItems);
            Properties.Settings.Default.Save();
            UpdateProgress(clbSonicDreamTeam, progBarSonicDreamTeam, lblSonicDreamTeam, "Sonic Dream Team");
        }
        private void clbSonicShadowGenerations_SelectedIndexChanged(object sender, EventArgs e)
        {
            var checkedItems = clbSonicShadowGenerations.CheckedIndices.Cast<int>().ToArray();
            Properties.Settings.Default.SonicShadowGenerationsCheckedItems = string.Join(",", checkedItems);
            Properties.Settings.Default.Save();
            UpdateProgress(clbSonicShadowGenerations, progBarSonicShadowGenerations, lblSonicShadowGenerations, "Sonic X Shadow Generations");
        }
    }
}
