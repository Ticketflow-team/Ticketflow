<#import "field.ftl" as field>
<#import "footer.ftl" as loginFooter>
<#macro username>
  <#assign label>
    <#if !realm.loginWithEmailAllowed>${msg("username")}<#elseif !realm.registrationEmailAsUsername>${msg("usernameOrEmail")}<#else>${msg("email")}</#if>
  </#assign>
  <@field.group name="username" label=label>
    <div class="${properties.kcInputGroup}">
      <div class="${properties.kcInputGroupItemClass} ${properties.kcFill}">
        <span class="${properties.kcInputClass} ${properties.kcFormReadOnlyClass}">
          <input id="kc-attempted-username" value="${auth.attemptedUsername}" readonly>
        </span>
      </div>
      <div class="${properties.kcInputGroupItemClass}">
        <a id="reset-login" class="${properties.kcFormPasswordVisibilityButtonClass} kc-login-tooltip"
              aria-label="${msg('restartLoginTooltip')}" href="${url.loginRestartFlowUrl}">
            <i class="fa-sync-alt fas" aria-hidden="true"></i>
            <span class="kc-tooltip-text">${msg("restartLoginTooltip")}</span>
        </a>
      </div>
    </div>
  </@field.group>
</#macro>

<#macro registrationLayout bodyClass="" displayInfo=false displayMessage=true displayRequiredFields=false>
<!DOCTYPE html>
<html class="${properties.kcHtmlClass!}"<#if realm.internationalizationEnabled> lang="${locale.currentLanguageTag}" dir="${(locale.rtl)?then('rtl','ltr')}"</#if>>

<head>
    <meta charset="utf-8">
    <meta http-equiv="Content-Type" content="text/html; charset=UTF-8" />
    <meta name="robots" content="noindex, nofollow">
    <meta name="viewport" content="width=device-width,initial-scale=1"/>
    <title>${msg("loginTitle",(realm.displayName!''))} — TicketFlow Guardian</title>
    <link rel="icon" href="${url.resourcesPath}/img/favicon.ico" />
    <#if properties.stylesCommon?has_content>
        <#list properties.stylesCommon?split(' ') as style>
            <link href="${url.resourcesCommonPath}/${style}" rel="stylesheet" />
        </#list>
    </#if>
    <#if properties.styles?has_content>
        <#list properties.styles?split(' ') as style>
            <link href="${url.resourcesPath}/${style}" rel="stylesheet" />
        </#list>
    </#if>
    <script type="importmap">
        {
            "imports": {
                "rfc4648": "${url.resourcesCommonPath}/vendor/rfc4648/rfc4648.js"
            }
        }
    </script>
    <#if properties.scripts?has_content>
        <#list properties.scripts?split(' ') as script>
            <script src="${url.resourcesPath}/${script}" type="text/javascript"></script>
        </#list>
    </#if>
    <#if scripts??>
        <#list scripts as script>
            <script src="${script}" type="text/javascript"></script>
        </#list>
    </#if>
    <script type="module" src="${url.resourcesPath}/js/passwordVisibility.js"></script>
    <script type="module">
        import { startSessionPolling } from "${url.resourcesPath}/js/authChecker.js";
        startSessionPolling("${url.ssoLoginInOtherTabsUrl?no_esc}");
    </script>
</head>

<body id="keycloak-bg" class="tf-body ${properties.kcBodyClass!}">

  <!-- Minimal Auth Header -->
  <header class="tf-navbar">
    <div class="tf-navbar-inner">
      <a href="http://localhost:3000/" class="tf-brand">
        <img src="${url.resourcesPath}/img/logo-ticket.png" alt="TicketFlow Guardian" width="28" height="28" class="tf-brand-logo" />
        <span class="tf-brand-text">TicketFlow <span class="tf-brand-accent">Guardian</span></span>
      </a>

      <a href="http://localhost:3000/#/events" class="tf-nav-back">← Back to events</a>
    </div>
  </header>

  <div class="tf-auth-page">
    <div class="tf-split-shell">

      <!-- Left Panel: Brand & 2x2 Trust Metrics (Fits inside 720p/900p viewport) -->
      <aside class="tf-editorial-panel">
        <div class="tf-editorial-top">
          <span class="tf-pill-badge">
            <span class="tf-dot-live" aria-hidden="true"></span>
            Verified Event Ticketing · OIDC PKCE
          </span>
          <h2 class="tf-editorial-title">Ticketing built on verified trust</h2>
          <p class="tf-editorial-subtitle">
            Discover live concerts, summits, and cultural gatherings with server-authoritative pricing, Stripe SAQ-A checkout, and passkey-secured rotating QR tickets.
          </p>
        </div>

        <div class="tf-trust-grid" aria-label="Security guarantees">
          <div class="tf-trust-card">
            <span class="tf-trust-metric">30s</span>
            <strong>Rotating Ed25519 QR</strong>
            <span>Anti-screenshot dynamic passes</span>
          </div>
          <div class="tf-trust-card">
            <span class="tf-trust-metric">0</span>
            <strong>Card numbers stored</strong>
            <span>Stripe SAQ-A isolated checkout</span>
          </div>
          <div class="tf-trust-card">
            <span class="tf-trust-metric">SHA-384</span>
            <strong>SRI &amp; Strict CSP</strong>
            <span>Trusted Types &amp; FIDO2 Passkeys</span>
          </div>
          <div class="tf-trust-card">
            <span class="tf-trust-metric">100%</span>
            <strong>Server-authoritative</strong>
            <span>Totals &amp; inventory enforced server-side</span>
          </div>
        </div>
      </aside>

      <!-- Right Panel: Pure White Auth Card -->
      <div class="tf-form-panel">
        <main class="${properties.kcLoginMain!}">
          <div class="${properties.kcLoginMainHeader!}">
            <div class="tf-mobile-brand">
              <img src="${url.resourcesPath}/img/logo-ticket.png" alt="" width="28" height="28" class="tf-brand-logo" />
              <span>TicketFlow Guardian</span>
            </div>
            <h1 class="${properties.kcLoginMainTitle!}" id="kc-page-title"><#nested "header"></h1>
            <p class="tf-card-subtitle">Sign in to access your verified tickets and portals.</p>
          </div>

          <div class="${properties.kcLoginMainBody!}">
            <#if !(auth?has_content && auth.showUsername() && !auth.showResetCredentials())>
                <#if displayRequiredFields>
                    <div class="${properties.kcContentWrapperClass!}">
                        <div class="${properties.kcLabelWrapperClass!} subtitle">
                            <span class="${properties.kcInputHelperTextItemTextClass!}">
                              <span class="${properties.kcInputRequiredClass!}">*</span> ${msg("requiredFields")}
                            </span>
                        </div>
                    </div>
                </#if>
            <#else>
                <#if displayRequiredFields>
                    <div class="${properties.kcContentWrapperClass!}">
                        <div class="${properties.kcLabelWrapperClass!} subtitle">
                            <span class="${properties.kcInputHelperTextItemTextClass!}">
                              <span class="${properties.kcInputRequiredClass!}">*</span> ${msg("requiredFields")}
                            </span>
                        </div>
                        <div class="${properties.kcFormClass} ${properties.kcContentWrapperClass}">
                            <#nested "show-username">
                            <@username />
                        </div>
                    </div>
                <#else>
                    <div class="${properties.kcFormClass} ${properties.kcContentWrapperClass}">
                      <#nested "show-username">
                      <@username />
                    </div>
                </#if>
            </#if>

            <#if displayMessage && message?has_content && (message.type != 'warning' || !isAppInitiatedAction??)>
                <div class="tf-alert pf-v5-c-alert pf-m-${(message.type = 'error')?then('danger', message.type)}">
                    <div class="${properties.kcAlertIconClass!}">
                        <#if message.type = 'success'><span class="${properties.kcFeedbackSuccessIcon!}"></span></#if>
                        <#if message.type = 'warning'><span class="${properties.kcFeedbackWarningIcon!}"></span></#if>
                        <#if message.type = 'error'><span class="${properties.kcFeedbackErrorIcon!}"></span></#if>
                        <#if message.type = 'info'><span class="${properties.kcFeedbackInfoIcon!}"></span></#if>
                    </div>
                    <span class="${properties.kcAlertTitleClass!} kc-feedback-text">${kcSanitize(message.summary)?no_esc}</span>
                </div>
            </#if>

            <#nested "form">

            <#if auth?has_content && auth.showTryAnotherWayLink()>
              <form id="kc-select-try-another-way-form" action="${url.loginAction}" method="post" novalidate="novalidate">
                  <input type="hidden" name="tryAnotherWay" value="on"/>
                  <button type="submit" id="try-another-way" class="${properties.kcButtonSecondaryClass} ${properties.kcButtonBlockClass} ${properties.kcMarginTopClass}">
                        ${kcSanitize(msg("doTryAnotherWay"))?no_esc}
                  </button>
              </form>
            </#if>

            <#nested "socialProviders">

            <#if displayInfo>
              <div id="kc-info" class="tf-footer-info">
                  <div id="kc-info-wrapper">
                      <#nested "info">
                  </div>
              </div>
            </#if>

            <div class="tf-form-bottom-links">
              <a href="http://localhost:3000/#/events">← Discover events</a>
              <a href="http://localhost:3000/#/organizer">Organizer portal →</a>
            </div>
          </div>
        </main>
        <@loginFooter.content/>
      </div>

    </div>
  </div>

</body>
</html>
</#macro>
