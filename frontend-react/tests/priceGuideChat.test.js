import test from "node:test";
import assert from "node:assert/strict";
import {
    answerPriceQuestion,
    PRICE_CHAT_GREETING,
    PRICE_CHAT_QUICK_REPLIES
} from "../src/priceGuideChat.js";

const RESULT = {
    suggestedPrice: 1500,
    min: 1450,
    max: 1550,
    mode: "model",
    sampleSize: 0
};

test("Given_Greeting_When_Asking_Then_IntroducesTheHelper", () => {
    assert.match(answerPriceQuestion("hello"), /price guide helper/i);
    assert.match(PRICE_CHAT_GREETING, /price guide helper/i);
});

test("Given_CalculationQuestion_When_Asking_Then_ExplainsTheModel", () => {
    const answer = answerPriceQuestion("How is it calculated?");
    assert.match(answer, /FastTree/);
    assert.match(answer, /sold listings/i);
});

test("Given_RangeQuestion_When_Asking_Then_ExplainsRmse", () => {
    const answer = answerPriceQuestion("What does the range mean?");
    assert.match(answer, /range/i);
    assert.match(answer, /RMSE/);
});

test("Given_BaselineQuestion_When_Asking_Then_ExplainsTheFallbackOrder", () => {
    const answer = answerPriceQuestion("What is baseline?");
    assert.match(answer, /comparable sold prices/i);
    assert.match(answer, /active asking prices/i);
});

test("Given_ConditionQuestion_When_Asking_Then_ExplainsConditionEffect", () => {
    const answer = answerPriceQuestion("Does condition matter?");
    assert.match(answer, /New/);
    assert.match(answer, /Worn/);
});

test("Given_CurrentSuggestionQuestion_When_ResultExists_Then_ShowsPriceAndRange", () => {
    const answer = answerPriceQuestion("What is my suggested price?", { result: RESULT });
    assert.match(answer, /1[.,]500 lei/);
    assert.match(answer, /ML model/);
    assert.match(answer, /range/i);
});

test("Given_CurrentSuggestionQuestion_When_NoResultExists_Then_AsksForTheForm", () => {
    const answer = answerPriceQuestion("What is my suggestion?");
    assert.match(answer, /no suggestion yet/i);
});

test("Given_BaselineResult_When_AskingForTheSuggestion_Then_NamesTheFallback", () => {
    const answer = answerPriceQuestion("What is my suggestion?", {
        result: { ...RESULT, mode: "baseline" }
    });
    assert.match(answer, /baseline fallback/);
});

test("Given_TrustQuestion_When_Asking_Then_RemindsItIsAdvisory", () => {
    const answer = answerPriceQuestion("Can I trust it?");
    assert.match(answer, /not a valuation/i);
    assert.match(answer, /final asking price/i);
});

test("Given_UnknownQuestion_When_Asking_Then_ListsWhatItCanDo", () => {
    assert.match(answerPriceQuestion("What is the weather?"), /I can explain/i);
});

test("Given_QuickReplies_Then_TheyAreQuestionsTheHelperUnderstands", () => {
    assert.equal(PRICE_CHAT_QUICK_REPLIES.length, 4);
    for (const question of PRICE_CHAT_QUICK_REPLIES) {
        assert.equal(typeof question, "string");
        assert.ok(question.endsWith("?"));
    }
});
