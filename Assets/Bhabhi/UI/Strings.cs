using System.Collections.Generic;
using System.Globalization;
using Bhabhi.Core.Cards;
using Bhabhi.Core.Engine;
using Bhabhi.Core.Profile;

namespace Bhabhi.UI
{
    /// <summary>All on-screen text. Each row is Hinglish, English, Hindi, in <see cref="Language"/> order.</summary>
    public static class Strings
    {
        public static Language Language { get; set; } = Language.English;

        private static readonly Dictionary<string, string[]> Table = new Dictionary<string, string[]>
        {
            ["tagline"] = Row("Cards khatam karo, Bhabhi mat bano", "Empty your hand. Don't be the Bhabhi", "पत्ते ख़त्म करो, भाभी मत बनो"),
            ["playSolo"] = Row("Akele khelo", "Play Solo", "अकेले खेलो"),
            ["playFamily"] = Row("Family / Friends", "Family / Friends", "परिवार / दोस्त"),
            ["rules"] = Row("Rules", "Rules", "नियम"),
            ["score"] = Row("Score", "Score", "स्कोर"),
            ["settings"] = Row("Settings", "Settings", "सेटिंग्स"),
            ["back"] = Row("Back", "Back", "वापस"),
            ["menu"] = Row("Menu", "Menu", "मेनू"),
            ["points"] = Row("{0} pts", "{0} pts", "{0} अंक"),
            ["winRate"] = Row("{0}% jeet", "{0}% wins", "{0}% जीत"),
            ["howMany"] = Row("Kitne players?", "How many players?", "कितने खिलाड़ी?"),
            ["difficulty"] = Row("Difficulty", "Difficulty", "कठिनाई"),
            ["Easy"] = Row("Easy", "Easy", "आसान"),
            ["Medium"] = Row("Medium", "Medium", "मध्यम"),
            ["Hard"] = Row("Hard", "Hard", "कठिन"),
            ["Human"] = Row("Insaan", "Human", "इंसान"),
            ["EasyInfo"] = Row("Bots aaram se khelte hain.", "Bots play casually.", "बॉट आराम से खेलते हैं।"),
            ["MediumInfo"] = Row("Bots bade cards jaldi nikalte hain.", "Bots shed high cards when it is safe.", "बॉट बड़े पत्ते जल्दी निकालते हैं।"),
            ["HardInfo"] = Row("Bots cards ginte hain.", "Bots count cards and plan ahead.", "बॉट पत्ते गिनते हैं।"),
            ["start"] = Row("Shuru karo", "Start", "शुरू करो"),
            ["names"] = Row("Kaun khel raha hai?", "Who is playing?", "कौन खेल रहा है?"),
            ["randomNames"] = Row("Random naam", "Random names", "रैंडम नाम"),
            ["passInfo"] = Row("Ek hi phone par baari-baari khelo.", "Take turns on one phone.", "एक ही फ़ोन पर बारी-बारी खेलो।"),
            ["needHumans"] = Row("Kam se kam 2 insaan chahiye", "At least 2 human players are needed", "कम से कम 2 इंसान चाहिए"),
            ["yourTurn"] = Row("Tumhari baari", "Your turn", "तुम्हारी बारी"),
            ["turnOf"] = Row("{0} ki baari", "{0}'s turn", "{0} की बारी"),
            ["leadAce"] = Row("Hukum ka ikka chalo", "Lead the Ace of Spades", "हुकुम का इक्का चलो"),
            ["leadAny"] = Row("Koi bhi card chalo", "Lead any card", "कोई भी पत्ता चलो"),
            ["follow"] = Row("{0} chalna zaroori hai", "Follow {0}", "{0} चलना ज़रूरी है"),
            ["voidThulla"] = Row("{0} nahi hai: koi bhi card, thulla!", "No {0}: any card is a thulla!", "{0} नहीं है: कोई भी पत्ता, थुल्ला!"),
            ["voidSafe"] = Row("{0} nahi hai: koi bhi card chalo", "No {0}: play any card", "{0} नहीं है: कोई भी पत्ता चलो"),
            ["play"] = Row("Chalo", "Play", "चलो"),
            ["hint"] = Row("Hint", "Hint", "हिंट"),
            ["hintShown"] = Row("Yeh card achha rahega", "This card is a good choice", "यह पत्ता अच्छा रहेगा"),
            ["onlyCard"] = Row("Yahi ek card chal sakte ho", "This is the only card you can play", "यही एक पत्ता चल सकते हो"),
            ["endTitle"] = Row("Tum SAFE ho!", "You're safe!", "तुम सुरक्षित हो!"),
            ["endTitleAll"] = Row("Sab SAFE hain!", "Everyone is safe!", "सब सुरक्षित हैं!"),
            ["endBody"] = Row("Ab sirf bots khel rahe hain. Result abhi dekhna hai?", "Only the bots are still playing. See the result now?", "अब सिर्फ़ बॉट खेल रहे हैं। नतीजा अभी देखना है?"),
            ["seeResult"] = Row("Result dekho", "See result", "नतीजा देखो"),
            ["keepWatching"] = Row("Dekhte raho", "Keep watching", "देखते रहो"),
            ["endGame"] = Row("Game khatam karo", "End game", "खेल ख़त्म करो"),
            ["watching"] = Row("Bots khel rahe hain", "The bots are finishing", "बॉट खेल पूरा कर रहे हैं"),
            ["sayHappy"] = Row("Ha ha!", "Ha ha!", "हा हा!"),
            ["sayShocked"] = Row("Baap re!", "So many!", "बाप रे!"),
            ["saySad"] = Row("Arre yaar!", "Oh no!", "अरे यार!"),
            ["sayPhew"] = Row("Main out!", "I'm out!", "मैं बाहर!"),
            ["sayLost"] = Row("Haar pakki!", "I can't win!", "हार पक्की!"),
            ["oneTap"] = Row("Ek tap mein card chalo", "Play with one tap", "एक टैप में पत्ता चलो"),
            ["autoPlay"] = Row("Akela card apne aap chalo", "Auto-play the only card", "अकेला पत्ता अपने आप चलो"),
            ["takeLeft"] = Row("Baayein se lo", "Take from left", "बाएँ से लो"),
            ["takeTitle"] = Row("{0} ke cards loge?", "Take {0}'s cards?", "{0} के पत्ते लोगे?"),
            ["takeBody"] = Row("Saare cards ({1}) tumhe milenge aur {0} turant SAFE ho jayega.", "You get every card ({1}) and {0} is safe at once.", "सारे पत्ते ({1}) तुम्हें मिलेंगे और {0} तुरंत सुरक्षित।"),
            ["takeYes"] = Row("Haan, lo", "Take them", "हाँ, लो"),
            ["cancel"] = Row("Radd karo", "Cancel", "रद्द करो"),
            ["lastTrick"] = Row("Pichli baazi", "Last trick", "पिछली चाल"),
            ["lastClean"] = Row("Sab ne rang chala. Patte dher mein gaye.", "Everyone followed suit. The cards were discarded.", "सबने रंग चला। पत्ते ढेर में गए।"),
            ["lastThulla"] = Row("Thulla! {0} ne patte uthaye.", "Thulla! {0} picked the cards up.", "ठुल्ला! {0} ने पत्ते उठाए।"),
            ["close"] = Row("Band karo", "Close", "बंद करो"),
            ["waste"] = Row("Waste {0}", "Waste {0}", "ढेर {0}"),
            ["cards"] = Row("{0} cards", "{0} cards", "{0} पत्ते"),
            ["oneCard"] = Row("1 card", "1 card", "1 पत्ता"),
            ["safe"] = Row("SAFE #{0}", "SAFE #{0}", "सुरक्षित #{0}"),
            ["thulla"] = Row("THULLA! {0} ne {1} cards uthaye", "THULLA! {0} picks up {1} cards", "थुल्ला! {0} ने {1} पत्ते उठाए"),
            ["escaped"] = Row("{0} SAFE ho gaya!", "{0} is safe!", "{0} सुरक्षित!"),
            ["took"] = Row("{0} ne {1} ke cards le liye", "{0} took {1}'s cards", "{0} ने {1} के पत्ते लिए"),
            ["drew"] = Row("{0} ne aakhri mauka card uthaya", "{0} drew a last-chance card", "{0} ने आख़िरी मौका पत्ता उठाया"),
            ["passTitle"] = Row("Phone pass karo", "Pass the phone", "फ़ोन आगे दो"),
            ["passTo"] = Row("{0} ki baari hai", "It is {0}'s turn", "{0} की बारी है"),
            ["passBody"] = Row("Cards chhupe hue hain. Sirf {0} dekhe.", "Cards are hidden. Only {0} should look.", "पत्ते छिपे हैं। सिर्फ़ {0} देखे।"),
            ["ready"] = Row("Main {0} hoon, cards dikhao", "I'm {0}, show my cards", "मैं {0} हूँ, पत्ते दिखाओ"),
            ["paused"] = Row("Game ruka hua hai", "Game paused", "खेल रुका हुआ है"),
            ["pausedInfo"] = Row("Jab tak Continue nahi dabaoge, kuch nahi hilega.", "Nothing moves until you continue.", "जब तक जारी नहीं रखोगे, कुछ नहीं हिलेगा।"),
            ["continue"] = Row("Continue", "Continue", "जारी रखो"),
            ["exitTitle"] = Row("Game se bahar jaana hai?", "Exit this game?", "खेल से बाहर जाना है?"),
            ["exit"] = Row("Exit", "Exit", "बाहर जाओ"),
            ["updateTitle"] = Row("Update aa gaya", "Update available", "अपडेट आ गया"),
            ["updateBody"] = Row("Game ka naya version taiyar hai. Download hone tak khelte raho.", "A newer version of the game is ready. You can keep playing while it downloads.", "गेम का नया वर्शन तैयार है। डाउनलोड होने तक खेलते रहो।"),
            ["updateNow"] = Row("Abhi update karo", "Update now", "अभी अपडेट करो"),
            ["later"] = Row("Baad mein", "Later", "बाद में"),
            ["updateNeeded"] = Row("Update zaroori hai", "Update needed", "अपडेट ज़रूरी है"),
            ["updateNeededBody"] = Row("Yeh version ab nahi chalega. Score aur game safe rahenge.", "This version can no longer be used. Your score and game are kept.", "यह वर्शन अब नहीं चलेगा। स्कोर और गेम सुरक्षित रहेंगे।"),
            ["updateReady"] = Row("Update taiyar hai", "Update ready", "अपडेट तैयार है"),
            ["updateReadyBody"] = Row("Game ek baar band hokar khulega. Score aur game safe rahenge.", "The game closes and opens again. Your score and game are kept.", "गेम एक बार बंद होकर खुलेगा। स्कोर और गेम सुरक्षित रहेंगे।"),
            ["restartNow"] = Row("Abhi restart karo", "Restart now", "अभी रीस्टार्ट करो"),
            ["whatsNew"] = Row("Naya kya hai", "What's new", "नया क्या है"),
            ["whatsNewBody"] = Row("Game update ho gaya.", "The game was updated.", "गेम अपडेट हो गया।"),
            ["gotIt"] = Row("Theek hai", "Got it", "ठीक है"),
            ["news1"] = Row("Card ko kheench kar table par daalo", "Drag a card onto the table to play it", "पत्ते को खींचकर टेबल पर डालो"),
            ["news2"] = Row("Hint button achha card batata hai", "The Hint button suggests a good card", "हिंट बटन अच्छा पत्ता बताता है"),
            ["news3"] = Row("SAFE hone par game turant khatam karo", "Once you are safe, end the game at once", "सुरक्षित होने पर खेल तुरंत ख़त्म करो"),
            ["news4"] = Row("Naye chehre, naya table, smooth cards", "New faces, a new table and smoother cards", "नए चेहरे, नई टेबल, आसान चाल"),
            ["quitTitle"] = Row("Bhabhi Taash band karein?", "Exit Bhabhi Taash?", "भाभी ताश बंद करें?"),
            ["quitBody"] = Row("Score aur adhura game save rahega.", "Your score and any unfinished game stay saved.", "स्कोर और अधूरा खेल सेव रहेगा।"),
            ["stay"] = Row("Yahin raho", "Stay", "यहीं रहो"),
            ["continueGame"] = Row("Game jaari rakho", "Continue game", "खेल जारी रखो"),
            ["restartTitle"] = Row("Naye sire se shuru karein?", "Restart the game?", "फिर से शुरू करें?"),
            ["leaveBody"] = Row("Yeh haar mani jayegi (conceded).", "It will count as conceded.", "इसे हार माना जाएगा।"),
            ["leaveSafe"] = Row("Tum SAFE ho, score nahi katega.", "You are already safe, so nothing is lost.", "तुम सुरक्षित हो, अंक नहीं कटेंगे।"),
            ["resumeTitle"] = Row("Game wahin se khelein?", "Resume your game?", "खेल वहीं से खेलें?"),
            ["resumeSolo"] = Row("Tumhara solo game trick {0} par save hai.", "Your solo game is saved at trick {0}.", "तुम्हारा अकेला खेल चाल {0} पर सेव है।"),
            ["resumeFamily"] = Row("Tumhara family game trick {0} par save hai.", "Your family game is saved at trick {0}.", "तुम्हारा परिवार वाला खेल चाल {0} पर सेव है।"),
            ["resumeCost"] = Row("Naya game shuru kiya to yeh haar mani jayegi.", "Starting a new game counts it as conceded.", "नया खेल शुरू किया तो इसे हार माना जाएगा।"),
            ["resumeEnds"] = Row("Naya game shuru kiya to yeh khatam ho jayega.", "Starting a new game ends it.", "नया खेल शुरू किया तो यह ख़त्म हो जाएगा।"),
            ["resumeYes"] = Row("Wahin se khelo", "Resume", "वहीं से खेलो"),
            ["newGame"] = Row("Naya game", "New game", "नया खेल"),
            ["restart"] = Row("Restart", "Restart", "फिर से"),
            ["youSafe"] = Row("Tum SAFE!", "You're safe!", "तुम सुरक्षित!"),
            ["youLose"] = Row("Tum {0} ban gaye!", "You are the {0}!", "तुम {0} बन गए!"),
            ["xLoses"] = Row("{0}: {1}!", "{0} is the {1}!", "{0}: {1}!"),
            ["conceded"] = Row("Game chhod diya", "Game conceded", "खेल छोड़ दिया"),
            ["matchStats"] = Row("{0} tricks, {1}", "{0} tricks, {1}", "{0} चालें, {1}"),
            ["playAgain"] = Row("Phir se khelo", "Play Again", "फिर से खेलो"),
            ["home"] = Row("Home", "Home", "होम"),
            ["winPercent"] = Row("Jeet %", "Winning %", "जीत %"),
            ["wins"] = Row("Jeet / games", "Wins / games", "जीत / खेल"),
            ["bhabhiCount"] = Row("{0} bane", "Times {0}", "{0} बने"),
            ["concededCount"] = Row("Chhode hue", "Conceded", "छोड़े हुए"),
            ["streakNone"] = Row("Abhi ki streak", "Current streak", "अभी लगातार"),
            ["streakWin"] = Row("Abhi lagataar jeet", "Current winning streak", "अभी लगातार जीत"),
            ["streakLoss"] = Row("Abhi lagataar haar", "Current losing streak", "अभी लगातार हार"),
            ["bestStreak"] = Row("Sabse zyada lagataar jeet", "Longest winning streak", "सबसे ज़्यादा लगातार जीत"),
            ["worstStreak"] = Row("Sabse zyada lagataar haar", "Longest losing streak", "सबसे ज़्यादा लगातार हार"),
            ["statsNote"] = Row("Safe finish matlab jeet. Sirf solo games gine jaate hain.", "A safe finish is a win. Only solo games count.", "सुरक्षित रहना ही जीत है। सिर्फ़ अकेले वाले खेल गिने जाते हैं।"),
            ["yourName"] = Row("Tumhara naam", "Your name", "तुम्हारा नाम"),
            ["avatarColour"] = Row("Avatar", "Avatar", "अवतार"),
            ["resetScore"] = Row("Score reset karo", "Reset score", "स्कोर मिटाओ"),
            ["resetBody"] = Row("Saare stats hat jayenge. Wapas nahi aayenge.", "All statistics will be deleted. This cannot be undone.", "सारे आँकड़े मिट जाएँगे। वापस नहीं आएँगे।"),
            ["reset"] = Row("Reset", "Reset", "मिटाओ"),
            ["language"] = Row("Bhasha", "Language", "भाषा"),
            ["theme"] = Row("Table theme", "Table theme", "टेबल थीम"),
            ["Classic"] = Row("Classic", "Classic", "क्लासिक"),
            ["Green"] = Row("Green", "Green", "हरा"),
            ["Midnight"] = Row("Midnight", "Midnight", "मिडनाइट"),
            ["sound"] = Row("Sound", "Sound", "आवाज़"),
            ["vibration"] = Row("Vibration", "Vibration", "कंपन"),
            ["showLegal"] = Row("Valid cards dikhao", "Highlight playable cards", "सही पत्ते दिखाओ"),
            ["reduceMotion"] = Row("Kam animation", "Reduce motion", "कम ऐनिमेशन"),
            ["fourColour"] = Row("4-colour deck", "Four-colour deck", "चार रंग के पत्ते"),
            ["trick1"] = Row("Trick 1 protected (Thulla maaf)", "Trick 1 protected (no thulla)", "पहली चाल में थुल्ला माफ़"),
            ["strictAce"] = Row("Hukum ke ikke se shuru", "Must open with Ace of Spades", "हुकुम के इक्के से शुरू"),
            ["lastCard"] = Row("Last-card rule", "Last-card rule", "आख़िरी पत्ते का नियम"),
            ["WasteDraw"] = Row("Waste se", "Waste", "ढेर से"),
            ["NeighborDraw"] = Row("Padosi se", "Neighbour", "पड़ोसी से"),
            ["FreeEscape"] = Row("Free", "Free", "फ़्री"),
            ["handedness"] = Row("Play button", "Play button side", "चलो बटन"),
            ["Left"] = Row("Left", "Left", "बाएँ"),
            ["Center"] = Row("Center", "Center", "बीच"),
            ["Right"] = Row("Right", "Right", "दाएँ"),
            ["loserLabel"] = Row("Haarne wale ka naam", "Loser is called", "हारने वाले का नाम"),
            ["speed"] = Row("Bot speed", "Bot speed", "बॉट की गति"),
            ["gameplay"] = Row("Game rules (agle game se)", "Game rules (from the next game)", "खेल के नियम (अगले खेल से)"),
            ["Bhabhi"] = Row("Bhabhi", "Bhabhi", "भाभी"),
            ["Pabho"] = Row("Pabho", "Pabho", "पाभो"),
            ["Donkey"] = Row("Donkey", "Donkey", "गधा"),
            ["Spades"] = Row("Hukum", "Spades", "हुकुम"),
            ["Hearts"] = Row("Paan", "Hearts", "पान"),
            ["Diamonds"] = Row("Eent", "Diamonds", "ईंट"),
            ["Clubs"] = Row("Chidi", "Clubs", "चिड़ी"),
            ["next"] = Row("Aage", "Next", "आगे"),
            ["letsPlay"] = Row("Chalo khelein", "Let's play", "चलो खेलें"),
            ["skip"] = Row("Skip", "Skip", "छोड़ो"),
            ["privacy"] = Row("Privacy policy", "Privacy policy", "गोपनीयता नीति"),
            ["v1t"] = Row("Koi data nahi liya jaata", "No data is collected", "कोई डेटा नहीं लिया जाता"),
            ["v1b"] = Row(
                "Bhabhi Taash ek offline game hai. Yeh tumhara koi personal data collect, send, share ya sell nahi karta. Koi account, ads, analytics ya purchase nahi hai, aur game kabhi internet use nahi karta. Naya version hai ya nahi, yeh Google Play batata hai.",
                "Bhabhi Taash is an offline game. It does not collect, send, share or sell any personal data. It has no account, ads, analytics or purchases, and it never uses the internet. Google Play tells it when there is a newer version.",
                "भाभी ताश एक ऑफ़लाइन खेल है। यह तुम्हारा कोई निजी डेटा इकट्ठा नहीं करता, न भेजता, न बाँटता और न बेचता है। इसमें कोई खाता, विज्ञापन, ट्रैकिंग या ख़रीदारी नहीं है, और यह कभी इंटरनेट इस्तेमाल नहीं करता। नया वर्शन है या नहीं, यह Google Play बताता है।"),
            ["v2t"] = Row("Tumhare phone mein save", "Saved on your phone", "तुम्हारे फ़ोन में सेव"),
            ["v2b"] = Row(
                "Naam, avatar ka rang, score, settings aur adhura game (family game ke naam bhi) isi phone mein save hote hain. Agar Android backup on hai, to tumhare apne Google account mein ek copy ho sakti hai.",
                "Your name, avatar colour, scores, settings and an unfinished game (with the names typed for a family game) are saved on this phone. If Android backup is on, your own Google account may hold a copy.",
                "तुम्हारा नाम, अवतार का रंग, स्कोर, सेटिंग्स और अधूरा खेल (परिवार वाले खेल के नाम भी) इसी फ़ोन में सेव होते हैं। अगर Android बैकअप चालू है, तो तुम्हारे अपने Google खाते में एक कॉपी हो सकती है।"),
            ["v3t"] = Row("Data hatana", "Deleting your data", "डेटा मिटाना"),
            ["v3b"] = Row(
                "Score page par \"Score reset karo\" se saare stats hat jaate hain. App uninstall karne ya uska storage clear karne se is phone se sab kuch hat jaata hai.",
                "\"Reset score\" on the Score page clears your statistics. Uninstalling the app or clearing its storage removes everything from this phone.",
                "स्कोर पेज पर \"स्कोर मिटाओ\" से सारे आँकड़े मिट जाते हैं। ऐप हटाने या उसका स्टोरेज साफ़ करने से इस फ़ोन से सब कुछ मिट जाता है।"),
            ["v4t"] = Row("Permission, bachche, contact", "Permissions, children, contact", "अनुमति, बच्चे, संपर्क"),
            ["v4b"] = Row(
                "Game sirf vibration use karta hai, jo Settings mein band ho sakta hai. Bachchon ka bhi koi data nahi liya jaata, aur koi satta nahi hai. Contact: Google Play par diya gaya developer email.",
                "The game only uses vibration, which you can turn off in Settings. It collects nothing from children either, and has no betting. Contact: the developer email on Google Play.",
                "खेल सिर्फ़ कंपन इस्तेमाल करता है, जिसे सेटिंग्स में बंद कर सकते हैं। बच्चों का भी कोई डेटा नहीं लिया जाता, और कोई सट्टा नहीं है। संपर्क: Google Play पर दिया गया डेवलपर ईमेल।"),
            ["r1t"] = Row("Goal", "Goal", "लक्ष्य"),
            ["r1b"] = Row("Apne saare cards khatam karo. Jiske paas last me cards bachein, wahi Bhabhi.", "Get rid of all your cards. The last player holding cards is the Bhabhi.", "अपने सारे पत्ते ख़त्म करो। जिसके पास आख़िर में पत्ते बचें, वही भाभी।"),
            ["r2t"] = Row("Suit follow karo", "Follow suit", "रंग चलो"),
            ["r2b"] = Row("Jo suit chala hai wahi chalo. Sabne follow kiya to cards hat jaate hain aur sabse bada card agli trick shuru karta hai.", "Play the suit that was led if you have it. If everyone follows, the cards are discarded and the highest card leads next.", "जो रंग चला है वही चलो। सबने वही चला तो पत्ते हट जाते हैं और सबसे बड़ा पत्ता अगली चाल शुरू करता है।"),
            ["r3t"] = Row("Thulla", "Thulla", "थुल्ला"),
            ["r3b"] = Row("Suit nahi hai? Koi bhi card maaro. Trick wahin rukti hai aur sabse bade card wala saare cards uthata hai.", "No card of that suit? Play anything. The trick stops and whoever has the highest card of the suit picks everything up.", "वह रंग नहीं है? कोई भी पत्ता मारो। चाल वहीं रुकती है और सबसे बड़े पत्ते वाला सब उठाता है।"),
            ["r4t"] = Row("Shuruaat", "Opening", "शुरुआत"),
            ["r4b"] = Row("Hukum ke ikke wala pehli chaal chalta hai. Pehli trick me thulla maaf hai.", "The Ace of Spades leads the first trick. A thulla has no effect on that trick.", "हुकुम के इक्के वाला पहली चाल चलता है। पहली चाल में थुल्ला माफ़ है।"),
            ["r5t"] = Row("Aakhri card", "Last card", "आख़िरी पत्ता"),
            ["r5b"] = Row("Aakhri card se trick jeet gaye to ek card uthao aur wahi chalo. Pehle waste se, waste khaali ho to baayein player se.", "If your last card wins the trick, you draw one more card and must lead it: from the waste pile, or from the player on your left if it is empty.", "आख़िरी पत्ते से चाल जीते तो एक पत्ता उठाओ और वही चलो: पहले ढेर से, ख़ाली हो तो बाएँ खिलाड़ी से।"),
            ["r6t"] = Row("Baayein se lo", "Take from left", "बाएँ से लो"),
            ["r6b"] = Row("Chaal shuru karne se pehle baayein player ke saare cards le sakte ho. Woh turant SAFE ho jata hai. Do players bachne par band.", "Before you lead, you may take every card from the player on your left, who is then safe. Not available with two players left.", "चाल शुरू करने से पहले बाएँ खिलाड़ी के सारे पत्ते ले सकते हो। वह तुरंत सुरक्षित। दो खिलाड़ी बचने पर बंद।"),
            ["r7t"] = Row("Points", "Points", "अंक"),
            ["r7b"] = Row("Pehle safe ko utne points jitne player, phir har agle ko ek kam. Bhabhi ko 1.", "First safe gets one point for every player, each next player one less. The Bhabhi gets 1.", "पहले सुरक्षित को उतने अंक जितने खिलाड़ी, फिर हर अगले को एक कम। भाभी को 1।"),
            ["errTurn"] = Row("Abhi nahi kar sakte", "Not possible right now", "अभी नहीं कर सकते"),
            ["errLeft"] = Row("Sirf tumhare baayein wale player ke cards", "Only the player on your left", "सिर्फ़ तुम्हारे बाएँ वाले खिलाड़ी के पत्ते"),
            ["defaultName"] = Row("Player", "Player", "खिलाड़ी"),
            ["playerN"] = Row("Player {0}", "Player {0}", "खिलाड़ी {0}"),
            ["errTakeOff"] = Row("Yeh rule settings me band hai", "This rule is off in Settings", "यह नियम सेटिंग्स में बंद है"),
            ["errTakeLate"] = Row("Sirf trick shuru hone se pehle", "Only before you lead a trick", "सिर्फ़ चाल शुरू करने से पहले"),
            ["errTakeTwo"] = Row("Sirf 2 players bache hain", "Not with two players left", "सिर्फ़ 2 खिलाड़ी बचे हैं"),
            ["errDrawn"] = Row("Uthaya hua card chalo", "You must lead the drawn card", "उठाया हुआ पत्ता चलो"),
        };

        public static IEnumerable<string> Keys => Table.Keys;

        public static string Get(string key, params object[] args)
        {
            string text = Table[key][(int)Language];
            return args.Length == 0 ? text : string.Format(CultureInfo.InvariantCulture, text, args);
        }

        public static string Suit(Suit suit) => Get(suit.ToString());

        public static string Explain(MoveError error, Suit? led)
        {
            switch (error)
            {
                case MoveError.MustLeadAceOfSpades: return Get("leadAce");
                case MoveError.MustFollowSuit when led != null: return Get("follow", Suit(led.Value));
                case MoveError.TakeDisabled: return Get("errTakeOff");
                case MoveError.TakeOnlyBeforeLead: return Get("errTakeLate");
                case MoveError.TakeBlockedForLastTwo: return Get("errTakeTwo");
                case MoveError.NotLeftNeighbour: return Get("errLeft");
                case MoveError.MustLeadDrawnCard: return Get("errDrawn");
                default: return Get("errTurn");
            }
        }

        private static string[] Row(string hinglish, string english, string hindi) => new[] { hinglish, english, hindi };
    }
}
