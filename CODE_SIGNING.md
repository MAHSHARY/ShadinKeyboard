# ফ্রি কোড সাইনিং গাইড (SignPath Foundation — Open Source)

যেকোনো পিসিতে **Windows SmartScreen ("Windows protected your PC")** ওয়ার্নিং ছাড়া `ShadinKeyboard_Setup.msi` চালানোর জন্য **SignPath Foundation** ওপেন-সোর্স প্রজেক্টকে সম্পূর্ণ ফ্রিতে ট্রাস্টেড Code Signing দেয়।

## এই প্রজেক্টে যা ইতিমধ্যেই প্রস্তুত করা হয়েছে:
1. `LICENSE` — MIT ওপেন-সোর্স লাইসেন্স যুক্ত করা হয়েছে।
2. `.github/workflows/build-and-sign.yml` — GitHub Actions অটো-বিল্ড ও SignPath সাইনিং ওয়ার্কফ্লো যুক্ত করা হয়েছে।

## আপনার করণীয় ধাপসমূহ:
1. **GitHub-এ পাবলিক রিপোজিটরি তৈরি করুন:**
   - GitHub-এ লগইন করে একটি নতুন **Public** রিপোজিটরি (যেমন `ShadinKeyboard`) তৈরি করুন।
   - `ShadinKeyboard` ফোল্ডারের সব ফাইল সেখানে `git push` করুন।
2. **SignPath Foundation-এ ফ্রি আবেদন করুন:**
   - ভিজিট করুন: https://about.signpath.io/product/open-source
   - আপনার GitHub অ্যাকাউন্ট দিয়ে SignPath-এ সাইন-আপ করে আপনার পাবলিক `ShadinKeyboard` রিপোজিটরিটি ওপেন-সোর্স ফ্রি প্ল্যানের জন্য সাবমিট করুন (SignPath টিম রিভিউ করে ফ্রি সার্টিফিকেট অ্যাক্টিভেট করে দেবে)।
3. **GitHub Secrets ও Variables সেট করুন:**
   - SignPath অনুমোদন পাওয়ার পর আপনার GitHub রিপোজিটরির **Settings ➔ Secrets and variables ➔ Actions**-এ নিচের তথ্যগুলো বসান:
     - **Secret:** `SIGNPATH_API_TOKEN`
     - **Variables:** `SIGNPATH_ORGANIZATION_ID`, `SIGNPATH_PROJECT_SLUG`, `SIGNPATH_SIGNING_POLICY_SLUG`
4. **ডিজিটালি সাইনড ইনস্টলার ডাউনলোড করুন:**
   - GitHub-এর **Actions** ট্যাব থেকে ওয়ার্কফ্লো রান করলেই `shadin-keyboard-signed` আর্টিফ্যাক্ট হিসেবে ট্রাস্টেড সার্টিফিকেট দিয়ে সাইন করা `ShadinKeyboard.exe` এবং `ShadinKeyboard_Setup.msi` ডাউনলোড করতে পারবেন।
