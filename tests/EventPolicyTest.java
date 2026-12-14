import com.echoglyph.xr.EventPolicy;
public class EventPolicyTest {
    static int checks;
    static void expect(boolean condition, String text) { checks++; if (!condition) throw new AssertionError(text); }
    public static void main(String[] args) {
        EventPolicy p = new EventPolicy();
        expect(!p.accept("ALARM", .9f, .55f, 0, false), "Sustained event needs two hits");
        expect(p.accept("ALARM", .9f, .55f, 480, false), "Two hits accepted");
        expect(!p.accept("ALARM", .99f, .55f, 960, false), "Cooldown suppresses repeat");
        expect(p.accept("DOOR", .9f, .5f, 1000, true), "Strong impulse accepted independently");
        expect(!p.accept("DOOR", Float.NaN, .5f, 9000, true), "NaN rejected");
        expect(!p.accept("DOOR", 1.1f, .5f, 9000, true), "Invalid score rejected");
        expect(!p.accept("ALARM", .1f, .55f, 10000, false), "Low score rejected");
        expect(!p.accept("ALARM", .9f, .55f, 10480, false), "Low score resets persistence");
        expect(p.accept("ALARM", .9f, .55f, 10960, false), "Recovery after cooldown");
        p.reset();
        expect(p.accept("DOOR", .9f, .5f, 0, true), "Reset starts fresh session");
        expect(!p.accept("NAME", .99f, .9f, 1000, false), "First keyword window held");
        expect(!p.accept("NAME", .99f, .9f, 5000, false), "A stale hit cannot satisfy consecutive evidence");
        expect(p.accept("NAME", .99f, .9f, 5480, false), "Fresh consecutive keyword hit accepted");
        expect(!p.accept("OTHER", .9f, Float.NaN, 0, true), "Invalid threshold rejected");
        
        // New category tests
        EventPolicy p2 = new EventPolicy();
        expect(!p2.accept("CROWD", .9f, .45f, 0, false), "CROWD needs two sustained hits");
        expect(p2.accept("CROWD", .9f, .45f, 480, false), "CROWD two-hit accepted");
        expect(!p2.accept("CROWD", .99f, .45f, 960, false), "CROWD cooldown suppresses");
        expect(p2.accept("PHONE", .9f, .5f, 1000, true), "PHONE strong impulse accepted");
        expect(!p2.accept("BABY", .9f, .45f, 2000, false), "BABY needs two sustained hits");
        expect(p2.accept("BABY", .9f, .45f, 2480, false), "BABY two-hit accepted");
        expect(p2.accept("CLAP", .9f, .55f, 10000, true), "CLAP strong impulse accepted");
        expect(!p2.accept("SPEECH", .7f, .6f, 20000, false), "SPEECH needs two sustained hits");
        expect(p2.accept("SPEECH", .7f, .6f, 20480, false), "SPEECH two-hit accepted");

        System.out.println("PASS: " + checks + " event-policy checks");
    }
}
