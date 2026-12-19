using System.Collections.Generic;

namespace PehliTankhwah
{
    public readonly struct Line
    {
        public readonly string Speaker, Urdu, English;
        /// <summary>How long the subtitle stays when there is no recording yet.</summary>
        public readonly float Seconds;

        public Line(string speaker, float seconds, string urdu, string english)
        {
            Speaker = speaker;
            Seconds = seconds;
            Urdu = urdu;
            English = english;
        }
    }

    /// <summary>
    /// Every spoken line. The key is also the recording's file name: put VO_Home_01.wav in
    /// Assets/Audio/Resources/Voice and the line "Home_01" uses it, with no other step.
    /// </summary>
    public static class Dialogue
    {
        public static readonly Dictionary<string, Line> Lines = new Dictionary<string, Line>
        {
            // Scene 2: home
            ["Home_01"] = new Line("Sana", 2.2f, "Aaj jaldi uth gaye?", "You're up early today?"),
            ["Home_02"] = new Line("Bilal", 4.2f, "Neend hi kahan aayi. Aaj pehli tankhwah milegi, Sana.", "Who could sleep? Today I get my first salary, Sana."),
            ["Home_03"] = new Line("Sana", 2.6f, "Sab se pehle kiraya dena hai.", "First we have to pay the rent."),
            ["Home_04"] = new Line("Bilal", 6.0f, "Kiraya bhi, aur tumhare liye naya jora bhi. InshaAllah, ab hamare halaat behtar ho jayenge.", "The rent, and a new dress for you too. InshaAllah, things will get better for us now."),
            ["Home_05"] = new Line("Sana", 3.6f, "Mujhe jora nahi chahiye. Bas time pe ghar aa jana.", "I don't need a dress. Just come home on time."),
            ["Home_06"] = new Line("Sana", 2.6f, "(hansti hai)", "(laughs)"),

            // Scene 3: office
            ["Office_01"] = new Line("Boss", 4.6f, "Bilal. Yeh lo, tumhari pehli tankhwah. Mehnat ki hai tum ne.", "Bilal. Here, your first salary. You worked hard for it."),
            ["Office_02"] = new Line("Bilal", 4.0f, "Shukriya, sir. Aap ko andaza nahi yeh mere liye kya hai.", "Thank you, sir. You have no idea what this means to me."),
            ["Office_03"] = new Line("Boss", 4.2f, "Raat ho gayi hai. Seedha ghar jana. Halaat theek nahi hain.", "It's dark now. Go straight home. Things aren't safe."),

            // Scene 4: phone call on the bike
            ["Bike_01"] = new Line("Bilal", 3.4f, "Mil gayi, Sana! Mil gayi! Bas, nikal raha hoon.", "I got it, Sana! I got it! I'm leaving now."),
            ["Bike_02"] = new Line("Sana", 3.4f, "Main ne aap ki pasand ka khana banaya hai. Jaldi aana.", "I made your favourite food. Come soon."),

            // Scenes 5 and 6: the road
            ["Ride_01"] = new Line("Bilal", 3.5f, "Kuch nahi hai. Kuch nahi hai.", "It's nothing. It's nothing."),
            ["Ride_02"] = new Line("Robber", 2.4f, "Oye! Gaari side pe laga!", "Hey! Pull over!"),
            ["Ride_03"] = new Line("Bilal", 4.5f, "Bach gaya. Ya Allah, bach gaya.", "I made it. Oh God, I made it."),

            // Scene 7: the lane
            ["Lane_01"] = new Line("Robber", 3.0f, "Phone de! Paise nikaal! Jaldi!", "Give the phone! Get the money out! Quick!"),
            ["Lane_02"] = new Line("Bilal", 3.8f, "Bhai, pehli tankhwah hai. Khuda ka wasta.", "Brother, it's my first salary. For God's sake."),
            ["Refuse_01"] = new Line("Bilal", 3.0f, "Nahi. Yeh meri mehnat hai.", "No. I earned this."),
            ["Give_01"] = new Line("Bilal", 5.0f, "Main ghar kya le ke jaunga? Main usay kya bataunga?", "What will I take home? What will I tell her?"),
            ["Give_02"] = new Line("Robber", 3.2f, "Chup! Chup kar! Log aa jayenge!", "Quiet! Shut up! People will come!"),
        };
    }
}
