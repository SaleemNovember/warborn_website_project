import { useNavigate } from "react-router-dom"
import { authApi } from "../../api/auth"
import { useAuth } from "../../context/AuthContext"
import { useAsyncAction } from "../../hooks/useAsyncAction"
import { formatDate } from "../../utils/formatDate"
import { ErrorMessage } from "../ErrorMessage"

const UserProfileCard = () => {
    const { user, logout, token } = useAuth()
    const navigate = useNavigate()

    const { error: deleteError, pending: deleting, run: deleteAccount } = useAsyncAction(
        () => authApi.deleteAccount(token),
        {
            onSuccess: () => {
                logout()
                navigate("/")
            },
        }
    )

    if (!user) return null

    const handleLogout = () => {
        logout()
        navigate("/")
    }

    const handleDeleteAccount = () => {
        const confirmed = window.confirm("Are you sure you want to delete your account?")

        if (!confirmed) return

        deleteAccount()
    }

    const joinDate = formatDate(user.createAt)

    return (
        <section className="login-section" aria-labelledby="profile-heading">
            <h2 id="profile-heading">User Info</h2>
            <dl className="detail-list profile-details">
                <div><dt>Name</dt><dd>{user.name ?? "-"}</dd></div>
                <div><dt>Role</dt><dd>{user.role ?? "-"}</dd></div>
                <div><dt>Duel Rank</dt><dd>{user.duelRank ?? "-"}</dd></div>
                <div><dt>Clan</dt><dd>{user.clanName ?? "-"}</dd></div>
                <div><dt>Clan Role</dt><dd>{user.clanRole || "-"}</dd></div>
                <div><dt>Member since</dt><dd>{joinDate}</dd></div>
            </dl>

            <ErrorMessage error={deleteError?.message} />

            <div className="login-actions">
                <button type="button" onClick={handleLogout}>Logout</button>
                <button type="button" onClick={handleDeleteAccount} disabled={deleting}>
                    {deleting ? "Deleting..." : "Delete User"}
                </button>
            </div>
        </section>
    )
}

export default UserProfileCard
