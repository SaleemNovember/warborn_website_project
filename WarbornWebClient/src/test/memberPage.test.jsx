import { render, screen, waitFor } from "@testing-library/react"
import userEvent from "@testing-library/user-event"
import { MemoryRouter } from "react-router-dom"
import { describe, expect, it, vi } from "vitest"
import Member from "../pages/Member"
import { membersApi } from "../api/members"

vi.mock("../api/members", () => ({
    membersApi: {
        list: vi.fn(),
        getById: vi.fn(),
    },
}))

const members = [
    {
        id: 1,
        name: "Alice",
        duelRank: "Veteran",
        clanId: 10,
        clanName: "Iron Wolves",
        clanRole: "Leader",
        createAt: "2026-01-15T00:00:00Z",
    },
    {
        id: 2,
        name: "Bob",
        duelRank: "Unranked",
        clanId: null,
        clanName: null,
        clanRole: "",
        createAt: "2026-02-20T00:00:00Z",
    },
]

describe("Member page", () => {
    it("selects a member with the keyboard and announces the pressed state", async () => {
        membersApi.list.mockResolvedValue(members)
        const user = userEvent.setup()

        render(
            <MemoryRouter>
                <Member />
            </MemoryRouter>
        )

        const aliceButton = await screen.findByRole("button", { name: "Alice" })
        aliceButton.focus()

        await user.keyboard("{Enter}")

        await waitFor(() => {
            expect(screen.getByRole("button", { name: "Alice" })).toHaveAttribute("aria-pressed", "true")
        })
        expect(screen.getByText("Veteran")).toBeInTheDocument()
        expect(screen.getByText("Iron Wolves")).toBeInTheDocument()
        expect(screen.getByRole("button", { name: "Bob" })).toHaveAttribute("aria-pressed", "false")
    })

    it("filters the list from the search field", async () => {
        membersApi.list.mockResolvedValue(members)
        const user = userEvent.setup()

        render(
            <MemoryRouter>
                <Member />
            </MemoryRouter>
        )

        await screen.findByRole("button", { name: "Alice" })

        await user.type(screen.getByLabelText("Find Member:"), "Bob")

        expect(screen.queryByRole("button", { name: "Alice" })).not.toBeInTheDocument()
        expect(screen.getByRole("button", { name: "Bob" })).toBeInTheDocument()
    })
})
