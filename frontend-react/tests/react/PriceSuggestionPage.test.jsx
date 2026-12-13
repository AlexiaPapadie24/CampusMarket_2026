import { beforeEach, describe, expect, it, vi } from "vitest";
import { render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { MemoryRouter } from "react-router-dom";
import { suggestPrice } from "../../src/api.js";
import PriceSuggestionPage from "../../src/pages/PriceSuggestionPage.jsx";

vi.mock("../../src/api.js", () => ({ suggestPrice: vi.fn() }));
vi.mock("../../src/components/PriceChat.jsx", () => ({
    default: () => <div aria-label="Price guide helper" />
}));

function renderPage() {
    const user = userEvent.setup();
    render(<MemoryRouter><PriceSuggestionPage /></MemoryRouter>);
    return user;
}

describe("PriceSuggestionPage", () => {
    beforeEach(() => {
        vi.clearAllMocks();
    });

    it("shows a validation message instead of calling the API when age is missing", async () => {
        const user = renderPage();

        await user.type(screen.getByLabelText("Price when new (lei)"), "200");
        await user.click(screen.getByRole("button", { name: "Get suggestion" }));

        expect(screen.getByRole("alert")).toHaveTextContent("Enter the age in months.");
        expect(suggestPrice).not.toHaveBeenCalled();
    });

    it("rejects an age outside the supported range", async () => {
        const user = renderPage();

        await user.type(screen.getByLabelText("Age in months"), "601");
        await user.type(screen.getByLabelText("Price when new (lei)"), "200");
        await user.click(screen.getByRole("button", { name: "Get suggestion" }));

        expect(screen.getByRole("alert")).toHaveTextContent("between 0 and 600 months");
        expect(suggestPrice).not.toHaveBeenCalled();
    });

    it("submits numeric inputs and renders the model suggestion and advisory range", async () => {
        const user = renderPage();
        suggestPrice.mockResolvedValue({
            suggestedPrice: 125,
            min: 100,
            max: 150,
            rmse: 25,
            mode: "model",
            sampleSize: 20
        });

        await user.type(screen.getByLabelText("Age in months"), "12");
        await user.type(screen.getByLabelText("Price when new (lei)"), "200");
        await user.click(screen.getByRole("button", { name: "Get suggestion" }));

        await waitFor(() => expect(suggestPrice).toHaveBeenCalledWith({
            category: "Textbooks",
            condition: "Good",
            ageInMonths: 12,
            originalPrice: 200
        }));
        expect(await screen.findByText("Suggested asking price")).toBeInTheDocument();
        expect(screen.getByText("Model")).toBeInTheDocument();
        expect(screen.getByText(/range uses the RMSE measured on its test set/)).toBeInTheDocument();
        expect(screen.getByText(/you decide the final price/i)).toBeInTheDocument();
        expect(screen.getByText(/never changes your listing automatically/i)).toBeInTheDocument();
    });

    it("shows the API error when the suggestion request fails", async () => {
        const user = renderPage();
        suggestPrice.mockRejectedValue(new Error("The API is unavailable."));

        await user.type(screen.getByLabelText("Age in months"), "12");
        await user.type(screen.getByLabelText("Price when new (lei)"), "200");
        await user.click(screen.getByRole("button", { name: "Get suggestion" }));

        expect(await screen.findByRole("alert")).toHaveTextContent("The API is unavailable.");
    });
});
